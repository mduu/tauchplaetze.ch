using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>
/// Welche Plätze ein Raster brauchen: öffentliche Plätze an Seen ohne Raster, mit um mehr als <see cref="TerrainRules.MovedMetres"/> verschobener Koordinate,
/// aus einer älteren <see cref="TerrainRules.Version"/>, mit Wunsch der Moderation oder mit Fehler vor mehr als <see cref="TerrainRules.RetryAfterFailure"/>.
/// Plätze, die nur wegen einer älteren Version anstehen, kommen zuletzt: Neue und verschobene Plätze warten nicht auf das Neurechnen aller.
/// </summary>
internal class TerrainBacklog(TauchplaetzeDbContext dbContext, TimeProvider time)
{
    /// <summary>Alle Plätze, die ein Raster haben können: öffentlich und an einem See.</summary>
    public Task<int> LakeSites(CancellationToken ct) => LakeSiteQuery().CountAsync(ct);

    public async Task<IReadOnlyList<(Guid Id, double Latitude, double Longitude)>> Sites(CancellationToken ct)
    {
        var sites = await LakeSiteQuery()
            .Select(d => new { d.Id, d.Location })
            .ToListAsync(ct);
        var terrains = await dbContext.SiteTerrains.AsNoTracking().ToDictionaryAsync(t => t.DiveSiteId, ct);
        var retryBefore = time.GetUtcNow() - TerrainRules.RetryAfterFailure;
        return [.. sites
            .Where(s => !terrains.TryGetValue(s.Id, out var terrain)
                || Distance.Km(s.Location, new NetTopologySuite.Geometries.Point(terrain.Longitude, terrain.Latitude)) * 1000 > TerrainRules.MovedMetres
                || terrain.Version < TerrainRules.Version
                || terrain.Status == TerrainStatus.Requested
                || (terrain.Status == TerrainStatus.Failed && terrain.CheckedAt < retryBefore))
            .OrderBy(s => terrains.TryGetValue(s.Id, out var terrain) && terrain.Version < TerrainRules.Version && terrain.Status != TerrainStatus.Requested)
            .Select(s => (s.Id, s.Location.Y, s.Location.X))];
    }

    private IQueryable<DiveSite> LakeSiteQuery() =>
        dbContext.DiveSites.AsNoTracking().Where(d => d.Status == DiveSiteStatus.Published && d.WaterBody!.WaterBodyType == WaterBodyType.Lake);
}
