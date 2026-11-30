using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.CrossCutting.Locks;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Terrain.Commands;

/// <summary>
/// Rechnet die Höhenraster der Plätze aus <see cref="TerrainBacklog"/>, höchstens <see cref="TerrainRules.SitesPerRun"/> pro Lauf (Story 007, «Daten»).
/// So bekommt ein neuer Platz seine 3D-Ansicht kurz nach der Freigabe. Nach einem Fehler bleibt ein bisheriges Raster sichtbar.
/// </summary>
public record GenerateTerrainsCommand;

/// <summary>
/// Ergebnis: gerechnete Plätze, davon mit Raster, davon mit geänderter 3D-Ansicht. <see cref="Skipped"/>: Ein anderer Lauf hielt den Lock.
/// Nur eine geänderte Ansicht leert den Output Cache.
/// </summary>
public record GenerateTerrainsResult(int Checked, int Ready, int Changed = 0, bool Skipped = false) : IPublicChange
{
    /// <inheritdoc />
    public bool ChangedPublicPages => Changed > 0;
}

internal class GenerateTerrainsHandler(
    TauchplaetzeDbContext dbContext,
    TerrainBacklog backlog,
    ITerrainSource source,
    ITerrainStore store,
    IRunLock runLock,
    TimeProvider time,
    ILogger<GenerateTerrainsHandler> logger) : ICommandHandler<GenerateTerrainsCommand, GenerateTerrainsResult>
{
    public const string LockName = "terrain";

    public async Task<GenerateTerrainsResult> Handle(GenerateTerrainsCommand command, CancellationToken ct = default)
    {
        await using var acquired = await runLock.TryAcquire(LockName, ct);
        if (acquired is null)
        {
            return new GenerateTerrainsResult(0, 0, Skipped: true);
        }

        var sites = (await backlog.Sites(ct)).Take(TerrainRules.SitesPerRun).ToList();
        var (ready, changed) = (0, 0);
        foreach (var (id, latitude, longitude) in sites)
        {
            var (terrain, viewChanged) = await Generate(id, latitude, longitude, ct);
            ready += terrain.Status == TerrainStatus.Ready ? 1 : 0;
            changed += viewChanged ? 1 : 0;
        }

        return new GenerateTerrainsResult(sites.Count, ready, changed);
    }

    /// <remarks>
    /// Die Ansicht ändert sich mit einer neuen Datei. Beim ersten Ergebnis ohne Fehler auch ohne Datei: Dann fällt der Rückfall auf die statischen Dateien weg.
    /// </remarks>
    private async Task<(SiteTerrain Terrain, bool ViewChanged)> Generate(Guid siteId, double latitude, double longitude, CancellationToken ct)
    {
        var grid = TerrainGrid.Around(latitude, longitude);
        var terrain = await dbContext.SiteTerrains.SingleOrDefaultAsync(t => t.DiveSiteId == siteId, ct);
        var previousFile = terrain?.File;
        var previouslyShown = terrain is not null && (terrain.File is not null || terrain.Status != TerrainStatus.Failed);
        if (terrain is null)
        {
            terrain = new SiteTerrain { DiveSiteId = siteId };
            dbContext.SiteTerrains.Add(terrain);
        }

        (terrain.Latitude, terrain.Longitude, terrain.CheckedAt) = (latitude, longitude, time.GetUtcNow());
        try
        {
            var lake = await source.Load(grid, ct);
            var data = lake is null ? null : grid.Encode(TerrainRules.LakeLevels[lake]);
            var file = data is null ? null : TerrainFiles.Name(grid.East, grid.North, data);
            if (data is not null)
            {
                await store.Save(file!, data, ct);
            }

            terrain.Status = lake is null ? TerrainStatus.NoBathymetry : data is null ? TerrainStatus.NotEnoughData : TerrainStatus.Ready;
            (terrain.Lake, terrain.File, terrain.East, terrain.North) = (lake, file, grid.East, grid.North);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Terrain for dive site {DiveSiteId} failed", siteId);
            terrain.Status = TerrainStatus.Failed;
        }

        await dbContext.SaveChangesAsync(ct);
        if (previousFile is not null && previousFile != terrain.File)
        {
            await DeleteUnused(previousFile, ct);
        }

        logger.LogInformation("Terrain for dive site {DiveSiteId}: {Status} ({Lake})", siteId, terrain.Status, terrain.Lake);
        var shown = terrain.File is not null || terrain.Status != TerrainStatus.Failed;
        return (terrain, terrain.File != previousFile || shown != previouslyShown);
    }

    /// <remarks>Zwei Plätze mit gleichem Ausschnitt teilen eine Datei. Ein Fehler beim Löschen hält den Lauf nicht auf.</remarks>
    private async Task DeleteUnused(string file, CancellationToken ct)
    {
        if (await dbContext.SiteTerrains.AnyAsync(t => t.File == file, ct))
        {
            return;
        }

        try
        {
            await store.Delete(file, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Deleting terrain file {File} failed", file);
        }
    }
}
