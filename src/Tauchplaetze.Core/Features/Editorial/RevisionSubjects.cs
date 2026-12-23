using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial;

internal static class RevisionSubjects
{
    /// <summary>Den Platz oder die Station gibt es, und sie ist nicht archiviert.</summary>
    public static Task<bool> IsEditable(this TauchplaetzeDbContext dbContext, RevisionSubject subject, Guid id, CancellationToken ct) =>
        subject == RevisionSubject.FillingStation
            ? dbContext.FillingStations.AnyAsync(s => s.Id == id && s.Status != FillingStationStatus.Archived, ct)
            : dbContext.DiveSites.AnyAsync(d => d.Id == id && d.Status != DiveSiteStatus.Archived, ct);

    public static IQueryable<MediaItem> Of(this IQueryable<MediaItem> items, RevisionSubject subject, Guid id) =>
        subject == RevisionSubject.FillingStation ? items.Where(m => m.FillingStationId == id) : items.Where(m => m.DiveSiteId == id);
}
