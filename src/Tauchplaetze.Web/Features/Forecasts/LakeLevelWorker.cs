using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Forecasts.Commands;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Forecasts;

/// <summary>Startet den Command `ImportLakeLevels` nach der Pause beim Start (`StartupGrace`) und danach im Intervall aus <see cref="JobSchedules.LakeLevel"/>. Enthält keine Fachlogik (ADR-006).</summary>
internal class LakeLevelWorker(JobRunner runner, StartupGrace grace, TimeProvider time, ILogger<LakeLevelWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await grace.Wait(stoppingToken);
        using var timer = new PeriodicTimer(JobSchedules.LakeLevel, time);
        do
        {
            await Run(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task Run(CancellationToken ct)
    {
        try
        {
            await runner.Run(JobName.LakeLevel, async (services, token) =>
            {
                var result = await services.GetRequiredService<ICommandHandler<ImportLakeLevelsCommand, ImportLakeLevelsResult>>()
                    .Handle(new ImportLakeLevelsCommand(), token);
                logger.LogInformation("Lake level import: {Stations} stations, {Missing} without values, {Norms} new norms, failed {Failed}, skipped {Skipped}",
                    result.Stations, result.StationsWithoutValues, result.Norms, result.Failed, result.Skipped);
                (string, int)[] counters = [("stations", result.Stations), ("withoutValues", result.StationsWithoutValues), ("norms", result.Norms)];
                return result.Skipped ? JobResult.Skipped() : result.Failed ? JobResult.Failed("Import failed", counters) : JobResult.Done(counters);
            }, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Lake level import failed");
        }
    }
}
