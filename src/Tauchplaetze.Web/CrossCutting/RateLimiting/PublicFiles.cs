using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Tauchplaetze.Web.CrossCutting.Hosting;

namespace Tauchplaetze.Web.CrossCutting.RateLimiting;

/// <summary>Grenzen für die Auslieferung von Fotos, Bildern für Instagram und Höhenrastern (`Media:Delivery`, `infrastructure.md`, «Fotos und 3D»).</summary>
internal class PublicFileOptions
{
    public const string Section = "Media:Delivery";

    /// <summary>Dateien pro Minute und Client im Dauerbetrieb.</summary>
    public int PerMinute { get; set; } = 120;

    /// <summary>So viele Dateien darf ein Client auf einmal holen, bevor <see cref="PerMinute"/> greift.</summary>
    public int Burst { get; set; } = 300;

    /// <summary>So viele MB darf ein Client auf einmal holen, bevor <see cref="ClientMbPerMinute"/> greift.</summary>
    public double ClientBurstMb { get; set; } = 150;

    public double ClientMbPerMinute { get; set; } = 2;

    /// <summary>Bilder für Instagram pro Stunde und Client.</summary>
    public int SocialPerHour { get; set; } = 20;

    /// <summary>Höchstens so viele GB pro Tag (UTC) über alle Clients, danach 503 bis Mitternacht. 0 schaltet die Grenze aus.</summary>
    public double DailyBudgetGb { get; set; } = 3;
}

/// <summary>
/// Schutz vor Kosten durch Egress: pro Client ein Limit nach Anzahl und eines nach Datenmenge, dazu ein Tagesbudget für alle zusammen.
/// Der Storage kann das nicht, darum liefert die App die Dateien aus.
/// </summary>
internal static class PublicFiles
{
    public const string RateLimitPolicy = "public-files";

    public const string SocialRateLimitPolicy = "social-files";

    /// <summary>Der Inhalt ändert sich nie: Eine neue Datei bekommt einen neuen Namen.</summary>
    public const string Immutable = "public, max-age=31536000, immutable";

    public static IServiceCollection AddPublicFiles(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<PublicFileOptions>(configuration.GetSection(PublicFileOptions.Section))
            .AddSingleton<PublicFileBudget>()
            .AddSingleton<ClientByteBudget>();

    public static void AddRateLimitPolicy(RateLimiterOptions options)
    {
        options.AddPolicy(SocialRateLimitPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter($"social:{RateLimits.ClientOf(context)}", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Settings(context).SocialPerHour,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
            }));
        options.AddPolicy(RateLimitPolicy, context =>
            RateLimitPartition.GetTokenBucketLimiter($"file:{RateLimits.ClientOf(context)}", _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = Settings(context).Burst,
                TokensPerPeriod = Settings(context).PerMinute,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
    }

    public static bool Handles(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName is RateLimitPolicy or SocialRateLimitPolicy;

    public static void Reject(HttpContext context)
    {
        WithoutStatusPage(context);
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.Headers.RetryAfter = "60";
    }

    /// <summary>
    /// Liefert die Datei aus <paramref name="load"/> aus. Hat der Client kein Guthaben mehr, 429. Ist das Tagesbudget aufgebraucht, 503.
    /// In beiden Fällen liest die App die Datei nicht aus dem Storage.
    /// Ein HEAD zählt nicht: Es sendet keinen Inhalt. <paramref name="daily"/> false nimmt die Datei vom Tagesbudget aus.
    /// </summary>
    public static async Task<IResult> Deliver(HttpContext context, Func<Task<(byte[] Content, string ContentType)?>> load, string cacheControl, bool daily = true)
    {
        WithoutStatusPage(context);
        var client = RateLimits.ClientOf(context);
        var perClient = context.RequestServices.GetRequiredService<ClientByteBudget>();
        var budget = context.RequestServices.GetRequiredService<PublicFileBudget>();
        if (daily && !budget.HasRoom())
        {
            return Refuse(context, StatusCodes.Status503ServiceUnavailable, "3600");
        }

        if (!perClient.TryReserve(client))
        {
            return Refuse(context, StatusCodes.Status429TooManyRequests, "60");
        }

        var file = await load();
        var sent = file is null || HeadRequests.IsHead(context) ? 0 : file.Value.Content.Length;
        perClient.Settle(client, sent);
        if (file is null)
        {
            return Results.NotFound();
        }

        if (daily)
        {
            budget.Charge(sent);
        }

        context.Response.Headers.CacheControl = cacheControl;
        return Results.File(file.Value.Content, file.Value.ContentType);
    }

    private static PublicFileOptions Settings(HttpContext context) => context.RequestServices.GetRequiredService<IOptions<PublicFileOptions>>().Value;

    private static IResult Refuse(HttpContext context, int statusCode, string retryAfter)
    {
        context.Response.Headers.RetryAfter = retryAfter;
        return Results.StatusCode(statusCode);
    }

    /// <summary>Ein Fehler bleibt eine leere Antwort. Die Seite «nicht gefunden» wäre für ein Bild nutzlos und selbst wieder Egress.</summary>
    private static void WithoutStatusPage(HttpContext context) => context.Features.Get<IStatusCodePagesFeature>()?.Enabled = false;
}

/// <summary>Zählt die ausgelieferten Bytes eines Tages (UTC) im Arbeitsspeicher. Ein Neustart beginnt bei null (eine Instanz, `infrastructure.md`).</summary>
internal sealed class PublicFileBudget(IOptions<PublicFileOptions> options, TimeProvider time, ILogger<PublicFileBudget> logger)
{
    /// <summary>Der Log-Alert `alert-photo-budget` sucht nach diesem Text (`deploy/modules/alerts.bicep`).</summary>
    private const string ReachedMessage = "Daily budget for public files reached ({BudgetGb} GB). Photos answer 503 until midnight UTC";

    private readonly Lock gate = new();

    private DateOnly day;

    private long sent;

    private bool reported;

    private long Limit => (long)(options.Value.DailyBudgetGb * 1024 * 1024 * 1024);

    public bool HasRoom()
    {
        if (Limit <= 0)
        {
            return true;
        }

        bool report;
        lock (gate)
        {
            StartDay();
            if (sent < Limit)
            {
                return true;
            }

            (report, reported) = (!reported, true);
        }

        if (report)
        {
            logger.LogError(ReachedMessage, options.Value.DailyBudgetGb);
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

/// <summary>
/// Guthaben pro Client in Bytes: <see cref="PublicFileOptions.ClientBurstMb"/> auf einmal, danach <see cref="PublicFileOptions.ClientMbPerMinute"/>.
/// Die Anzahl allein genügt nicht: Die grösste Bildgrösse ist rund zehnmal so gross wie die kleinste.
/// Das Guthaben darf ins Minus gehen. So zählt jede Datei ganz, auch wenn viele Anfragen zugleich laufen. Zählt im Arbeitsspeicher.
/// </summary>
internal sealed class ClientByteBudget(IOptions<PublicFileOptions> options, TimeProvider time)
{
    /// <summary>Vor dem Lesen kennt die App die Grösse nicht. Sie bucht diesen Betrag und gleicht danach aus.</summary>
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
