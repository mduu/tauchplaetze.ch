using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.Features.Terrain.Commands;
using Tauchplaetze.Core.Features.Terrain.Queries;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Terrain;

/// <summary>
/// Prüft im Intervall aus <see cref="JobSchedules.Terrain"/>, ob Plätze ein Höhenraster brauchen, und startet dann `GenerateTerrains` (Story 007). Enthält keine Fachlogik (ADR-006).
/// Der Command öffnet den Lock und lädt bei swisstopo, darum nur bei Arbeit.
/// </summary>
internal class TerrainWorker(JobRunner runner, StartupGrace grace, TimeProvider time, ILogger<TerrainWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await grace.Wait(stoppingToken);
        using var timer = new PeriodicTimer(JobSchedules.Terrain, time);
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
            await runner.Run(JobName.Terrain, async (services, token) =>
            {
                if (await services.GetRequiredService<IQueryHandler<GetTerrainBacklogQuery, int>>().Handle(new GetTerrainBacklogQuery(), token) == 0)
                {
                    return JobResult.Idle;
                }

                var result = await services.GetRequiredService<ICommandHandler<GenerateTerrainsCommand, GenerateTerrainsResult>>().Handle(new GenerateTerrainsCommand(), token);
                logger.LogInformation("Terrain run: {Checked} checked, {Ready} ready, {Changed} changed, skipped {Skipped}", result.Checked, result.Ready, result.Changed, result.Skipped);
                return result.Skipped ? JobResult.Skipped() : JobResult.Done(("checked", result.Checked), ("ready", result.Ready), ("changed", result.Changed));
            }, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Terrain run failed");
        }
    }
}
