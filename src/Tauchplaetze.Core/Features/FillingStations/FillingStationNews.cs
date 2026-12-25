using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.Features.FillingStations;

/// <summary>Füllstationen als Neuigkeit im Echolot und auf Instagram (Story 016, «Neuigkeiten und Instagram»).</summary>
internal static class FillingStationNews
{
    /// <summary>Neue Stationen zählen erst ab diesem Tag. Eine frühere Station zählt bei ihrer ersten Beschreibung.</summary>
    public static readonly DateOnly StartDay = new(2026, 12, 25);

    /// <summary>Alle öffentlichen Stationen mit Neuigkeit, jede genau einmal: neu nach dem Erstbestand oder erstmals beschrieben.</summary>
    public static async Task<List<StationNews>> Read(TauchplaetzeDbContext dbContext, CancellationToken ct)
    {
        var start = SwissTime.ToUtc(StartDay, 0);
        return await dbContext.FillingStations.AsNoTracking()
            .Where(s => s.Status == FillingStationStatus.Published)
            .Select(s => new { s.Id, s.Slug, s.Name, s.Locality, s.FirstPublishedAt, s.FirstDescribedAt, IsNew = !s.IsInitialStock && s.FirstPublishedAt >= start })
            .Where(s => s.IsNew || s.FirstDescribedAt != null)
            .Select(s => new StationNews(s.Id, s.Slug, s.Name, s.Locality, s.IsNew ? s.FirstPublishedAt!.Value : s.FirstDescribedAt!.Value, s.IsNew))
            .ToListAsync(ct);
    }
}

/// <param name="IsNew">Neu im Verzeichnis. Sonst war sie schon da und bekam zum ersten Mal Angaben zum Füllen.</param>
internal record StationNews(Guid Id, string Slug, string Name, string? Locality, DateTimeOffset At, bool IsNew);
