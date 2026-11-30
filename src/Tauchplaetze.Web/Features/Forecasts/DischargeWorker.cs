using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Forecasts.Commands;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Forecasts;

/// <summary>Startet den Command `ImportDischarge` nach der Pause beim Start (`StartupGrace`) und danach im Intervall aus <see cref="JobSchedules.Discharge"/>. Enthält keine Fachlogik (ADR-006).</summary>
internal class DischargeWorker(JobRunner runner, StartupGrace grace, TimeProvider time, ILogger<DischargeWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await grace.Wait(stoppingToken);
        using var timer = new PeriodicTimer(JobSchedules.Discharge, time);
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
            await runner.Run(JobName.Discharge, async (services, token) =>
            {
                var result = await services.GetRequiredService<ICommandHandler<ImportDischargeCommand, ImportDischargeResult>>()
                    .Handle(new ImportDischargeCommand(), token);
                logger.LogInformation("Discharge import: {Stations} stations, {Missing} without values, {Forecasts} new forecasts, failed {Failed}, skipped {Skipped}",
                    result.Stations, result.StationsWithoutValues, result.ForecastStations, result.Failed, result.Skipped);
                (string, int)[] counters = [("stations", result.Stations), ("withoutValues", result.StationsWithoutValues), ("forecasts", result.ForecastStations)];
                return result.Skipped ? JobResult.Skipped() : result.Failed ? JobResult.Failed("Import failed", counters) : JobResult.Done(counters);
            }, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Discharge import failed");
        }
    }
}
