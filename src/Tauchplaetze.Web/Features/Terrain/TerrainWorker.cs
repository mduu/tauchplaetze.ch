using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Terrain.Commands;
using Tauchplaetze.Core.Features.Terrain.Queries;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Terrain;

/// <summary>
/// Prüft alle 5 Minuten, ob Plätze ein Höhenraster brauchen, und startet dann `GenerateTerrains` (Story 007). Enthält keine Fachlogik (ADR-006).
/// Der Command öffnet den Lock und lädt bei swisstopo, darum nur bei Arbeit.
/// </summary>
internal class TerrainWorker(IServiceScopeFactory scopes, StartupGrace grace, TimeProvider time, ILogger<TerrainWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await grace.Wait(stoppingToken);
        using var timer = new PeriodicTimer(Interval, time);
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
            await using var scope = scopes.CreateAsyncScope();
            if (await scope.ServiceProvider.GetRequiredService<IQueryHandler<GetTerrainBacklogQuery, int>>().Handle(new GetTerrainBacklogQuery(), ct) == 0)
            {
                return;
            }

            var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<GenerateTerrainsCommand, GenerateTerrainsResult>>().Handle(new GenerateTerrainsCommand(), ct);
            logger.LogInformation("Terrain run: {Checked} checked, {Ready} ready, {Changed} changed, skipped {Skipped}", result.Checked, result.Ready, result.Changed, result.Skipped);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Terrain run failed");
        }
    }
}
