using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Caching;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Susv;

/// <summary>
/// Die sichtbaren Einträge des SUSV (Einschränkungen und Projekte) mit Plätzen und Texten in allen Sprachen, aus dem Daten-Cache.
/// Wenige hundert Einträge: Platzseiten, Listen und Karte filtern im Speicher.
/// </summary>
internal sealed class PublicSusvData(PublicDataCache cache)
{
    private static readonly Func<SusvEntry, bool> IsShownRestriction = SusvRules.ShownRestriction.Compile();

    private static readonly Func<SusvEntry, bool> IsShownProject = SusvRules.ShownProject.Compile();

    public async Task<IReadOnlyList<SusvEntry>> Restrictions(CancellationToken ct) => [.. (await Shown(ct)).Where(IsShownRestriction)];

    public async Task<IReadOnlyList<SusvEntry>> Projects(CancellationToken ct) => [.. (await Shown(ct)).Where(IsShownProject)];

    private Task<List<SusvEntry>> Shown(CancellationToken ct) =>
        cache.Get("susv", [], (dbContext, _, c) => dbContext.SusvEntries
            .AsNoTracking()
            .Where(e => e.ReviewStatus == SusvReviewStatus.Confirmed && e.RemovedAt == null)
            .Include(e => e.Translations)
            .Include(e => e.Sites)
            .AsSplitQuery()
            .ToListAsync(c), ct);
}
