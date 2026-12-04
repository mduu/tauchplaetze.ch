using Tauchplaetze.Core.Features.Jobs;

namespace Tauchplaetze.Web.CrossCutting.Jobs;

/// <summary>Startet täglich zu den Lokalzeiten <paramref name="runAt"/> (Schweiz) einen Command. Ein Fehler landet im Log, der nächste Termin läuft trotzdem.</summary>
internal abstract class DailyWorker(JobName job, IReadOnlyList<TimeOnly> runAt, JobRunner runner, TimeProvider time, ILogger logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var next = JobSchedules.NextDaily(time.GetUtcNow(), runAt);
            await Task.Delay(next - time.GetUtcNow(), time, stoppingToken);
            await RunGuarded(stoppingToken);
        }
    }

    /// <summary>Ruft den Command auf, schreibt das Ergebnis ins Log und gibt es für die Plattform zurück.</summary>
    protected abstract Task<JobResult> Run(IServiceProvider services, CancellationToken ct);

    private async Task RunGuarded(CancellationToken ct)
    {
        try
        {
            await runner.Run(job, Run, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "{Job} failed", GetType().Name);
        }
    }
}
