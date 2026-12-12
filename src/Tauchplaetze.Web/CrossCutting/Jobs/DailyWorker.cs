using Tauchplaetze.Core.Features.Jobs;

namespace Tauchplaetze.Web.CrossCutting.Jobs;

/// <summary>Startet täglich zu den Lokalzeiten <paramref name="runAt"/> (Schweiz) einen Command. Ein Fehler landet im Log, der nächste Termin läuft trotzdem.</summary>
internal abstract class DailyWorker(JobName job, IReadOnlyList<TimeOnly> runAt, JobRunner runner, TimeProvider time, ILogger logger) : BackgroundService
{
    private int running;

    private CancellationToken stopping;

    /// <summary>Startet einen Lauf ausserhalb der Termine im Hintergrund. <c>false</c>, wenn gerade ein Lauf aktiv ist.</summary>
    public bool StartNow() => StartNow(Run);

    /// <summary>Startet <paramref name="work"/> statt des üblichen Laufs, unter demselben Job. <c>false</c>, wenn gerade ein Lauf aktiv ist.</summary>
    protected bool StartNow(Func<IServiceProvider, CancellationToken, Task<JobResult>> work)
    {
        if (!TryEnter())
        {
            return false;
        }

        _ = Task.Run(() => RunEntered(work, stopping));
        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        stopping = stoppingToken;
        while (!stoppingToken.IsCancellationRequested)
        {
            var next = JobSchedules.NextDaily(time.GetUtcNow(), runAt);
            await Task.Delay(next - time.GetUtcNow(), time, stoppingToken);
            if (TryEnter())
            {
                await RunEntered(Run, stoppingToken);
            }
        }
    }

    /// <summary>Ruft den Command auf, schreibt das Ergebnis ins Log und gibt es für die Plattform zurück.</summary>
    protected abstract Task<JobResult> Run(IServiceProvider services, CancellationToken ct);

    private bool TryEnter() => Interlocked.CompareExchange(ref running, 1, 0) == 0;

    private async Task RunEntered(Func<IServiceProvider, CancellationToken, Task<JobResult>> work, CancellationToken ct)
    {
        try
        {
            await runner.Run(job, work, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "{Job} failed", GetType().Name);
        }
        finally
        {
            Volatile.Write(ref running, 0);
        }
    }
}
