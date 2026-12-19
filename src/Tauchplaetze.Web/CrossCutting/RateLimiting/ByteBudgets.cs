using Microsoft.Extensions.Options;

namespace Tauchplaetze.Web.CrossCutting.RateLimiting;

/// <summary>
/// Zählt die gesendeten Bytes eines Tages (UTC) im Arbeitsspeicher. Ein Neustart beginnt bei null (eine Instanz, `infrastructure.md`).
/// Ein Budget von 0 GB schaltet die Grenze aus.
/// </summary>
internal abstract class DailyByteBudget(string scope, double budgetGb, TimeProvider time, ILogger logger)
{
    /// <summary>Der Log-Alert `alert-photo-budget` sucht nach «Daily budget for» (`deploy/modules/alerts.bicep`).</summary>
    private const string ReachedMessage = "Daily budget for {Scope} reached ({BudgetGb} GB). Answering 503 until midnight UTC";

    private readonly long limit = (long)(budgetGb * 1024 * 1024 * 1024);

    private readonly Lock gate = new();

    private DateOnly day;

    private long sent;

    private bool reported;

    public bool HasRoom()
    {
        bool report;
        lock (gate)
        {
            StartDay();
            if (limit <= 0 || sent < limit)
            {
                return true;
            }

            (report, reported) = (!reported, true);
        }

        if (report)
        {
            logger.LogError(ReachedMessage, scope, budgetGb);
        }

        return false;
    }

    public void Charge(long bytes)
    {
        lock (gate)
        {
            StartDay();
            sent += bytes;
        }
    }

    private void StartDay()
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        if (today != day)
        {
            (day, sent, reported) = (today, 0, false);
        }
    }
}

/// <summary>Tagesbudget für alles, was die App sendet.</summary>
internal sealed class EgressBudget(IOptions<EgressOptions> options, TimeProvider time, ILogger<EgressBudget> logger)
    : DailyByteBudget("all responses", options.Value.DailyBudgetGb, time, logger);

/// <summary>
/// Guthaben pro Client in Bytes: <see cref="EgressOptions.ClientBurstMb"/> auf einmal, danach <see cref="EgressOptions.ClientMbPerMinute"/>.
/// Das Guthaben darf ins Minus gehen. So zählt jede Antwort ganz, auch wenn viele Anfragen zugleich laufen. Zählt im Arbeitsspeicher.
/// </summary>
internal sealed class ClientByteBudget(IOptions<EgressOptions> options, TimeProvider time)
{
    /// <summary>Vor der Antwort kennt die App die Grösse nicht. Sie bucht diesen Betrag und gleicht danach aus.</summary>
    private const long Reserve = 256 * 1024;

    private const int SweepEvery = 1000;

    private readonly Lock gate = new();

    private readonly Dictionary<string, (double Balance, DateTimeOffset At)> clients = [];

    private int calls;

    private double Burst => options.Value.ClientBurstMb * 1024 * 1024;

    /// <summary>False: kein Guthaben. Sonst ist <see cref="Reserve"/> gebucht, und <see cref="Settle"/> muss folgen.</summary>
    public bool TryReserve(string client)
    {
        lock (gate)
        {
            var now = time.GetUtcNow();
            Sweep(now);
            var balance = BalanceOf(client, now);
            if (balance <= 0)
            {
                return false;
            }

            clients[client] = (balance - Reserve, now);
            return true;
        }
    }

    /// <summary>Ersetzt die Reserve durch die wirklich gesendeten Bytes.</summary>
    public void Settle(string client, long bytes)
    {
        lock (gate)
        {
            var now = time.GetUtcNow();
            clients[client] = (Math.Min(Burst, BalanceOf(client, now) + Reserve - bytes), now);
        }
    }

    private double BalanceOf(string client, DateTimeOffset now) =>
        clients.TryGetValue(client, out var entry)
            ? Math.Min(Burst, entry.Balance + (now - entry.At).TotalMinutes * options.Value.ClientMbPerMinute * 1024 * 1024)
            : Burst;

    private void Sweep(DateTimeOffset now)
    {
        if (++calls % SweepEvery != 0)
        {
            return;
        }

        foreach (var client in clients.Keys.Where(c => BalanceOf(c, now) >= Burst).ToList())
        {
            clients.Remove(client);
        }
    }
}
