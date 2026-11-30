using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.Features.Terrain.Queries;

/// <summary>Stand des Rasters eines Platzes für den Admin-Bereich. <c>null</c>: noch nie gerechnet.</summary>
public record GetSiteTerrainStatusQuery(Guid DiveSiteId);

/// <summary><see cref="HasFile"/>: Die 3D-Ansicht ist aktiv, auch wenn der letzte Versuch scheiterte.</summary>
public record SiteTerrainStatus(TerrainStatus Status, bool HasFile, string? Lake, DateTimeOffset CheckedAt);

internal class GetSiteTerrainStatusHandler(TauchplaetzeDbContext dbContext) : IQueryHandler<GetSiteTerrainStatusQuery, SiteTerrainStatus?>
{
    public Task<SiteTerrainStatus?> Handle(GetSiteTerrainStatusQuery query, CancellationToken ct = default) =>
        dbContext.SiteTerrains.AsNoTracking()
            .Where(t => t.DiveSiteId == query.DiveSiteId)
            .Select(t => new SiteTerrainStatus(t.Status, t.File != null, t.Lake, t.CheckedAt))
            .SingleOrDefaultAsync(ct);
}
