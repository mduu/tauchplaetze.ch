using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Caching;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.FillingStations;

/// <summary>
/// Die öffentlichen Füllstationen mit Gasen und Texten in allen Sprachen, aus dem Daten-Cache.
/// Weniger als hundert Stationen: Liste, Karte und Kachel der Platzseite filtern im Speicher.
/// </summary>
internal sealed class PublicFillingStations(PublicDataCache cache)
{
    public Task<List<FillingStation>> All(CancellationToken ct) =>
        cache.Get("fillingstations", [], (dbContext, _, c) => dbContext.FillingStations
            .AsNoTracking()
            .Include(s => s.Gases)
            .Include(s => s.Translations)
            .AsSplitQuery()
            .Where(s => s.Status == FillingStationStatus.Published)
            .ToListAsync(c), ct);
}
