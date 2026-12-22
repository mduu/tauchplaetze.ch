using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.DiveSites.Queries;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Features.FillingStations.Queries;

/// <summary>
/// Sucht öffentliche Füllstationen für die Seite «Füllstationen» (Story 016): Text in Name und Ort, Region, Gase (alle gewählten zusammen),
/// Zugang und Betreiber (je eines der gewählten), nur mit Aussenfüllanlage. Ohne Standort alphabetisch, mit Standort nach Distanz.
/// </summary>
public record FindFillingStationsQuery(
    string Culture,
    string? Text = null,
    double? Latitude = null,
    double? Longitude = null,
    IReadOnlyCollection<SwissRegion>? Regions = null,
    IReadOnlyCollection<FillingGas>? Gases = null,
    IReadOnlyCollection<FillingStationAccess>? Accesses = null,
    IReadOnlyCollection<FillingStationOperator>? Operators = null,
    bool OutdoorOnly = false,
    int Page = 1,
    int PageSize = 30);

/// <summary>Eine Seite Treffer, dazu alle Treffer für die Karte. <see cref="StationCount"/> zählt alle öffentlichen Stationen.</summary>
public record FoundFillingStations(
    IReadOnlyList<FillingStationListItem> Stations,
    int Total,
    int Page,
    int PageCount,
    bool ByDistance,
    IReadOnlyList<FillingStationListItem> MapStations,
    int StationCount);

internal class FindFillingStationsHandler(TauchplaetzeDbContext dbContext) : IQueryHandler<FindFillingStationsQuery, FoundFillingStations>
{
    public async Task<FoundFillingStations> Handle(FindFillingStationsQuery query, CancellationToken ct = default)
    {
        var stations = await dbContext.FillingStations
            .AsNoTracking()
            .Include(s => s.Gases)
            .Include(s => s.Translations)
            .AsSplitQuery()
            .Where(s => s.Status == FillingStationStatus.Published)
            .ToListAsync(ct);

        var origin = query is { Latitude: not null, Longitude: not null } ? GeoPoints.Create(query.Latitude.Value, query.Longitude.Value) : null;
        var search = SearchText.Of(query.Text);
        var regions = query.Regions ?? [];
        var gases = query.Gases ?? [];
        var accesses = query.Accesses ?? [];
        var operators = query.Operators ?? [];
        var names = StringComparer.Create(CultureInfo.GetCultureInfo(query.Culture), true);

        var matches = stations
            .Where(s => search.Length == 0 || SearchText.Matches(search, s.Name, s.Locality))
            .Where(s => regions.Count == 0 || (SwissRegions.Of(s.Canton) is { } region && regions.Contains(region)))
            .Where(s => gases.All(g => s.Gases.Any(own => own.Gas == g)))
            .Where(s => accesses.Count == 0 || accesses.Contains(s.Access))
            .Where(s => operators.Count == 0 || operators.Contains(s.Operator))
            .Where(s => !query.OutdoorOnly || s.HasOutdoorFilling)
            .Select(s => new FillingStationListItem(
                s.Slug,
                s.Name,
                s.Locality,
                s.Canton?.Trim(),
                s.Operator,
                s.HasOutdoorFilling,
                s.Access,
                FillingStationProjection.GasesOf(s),
                FillingStationProjection.CreditOf(s, query.Culture),
                s.Location.Y,
                s.Location.X,
                origin is null ? null : Math.Round(Distance.Km(origin, s.Location), 1)))
            .ToList();

        var sorted = origin is null
            ? matches.OrderBy(m => m.Name, names).ToList()
            : matches.OrderBy(m => m.DistanceKm).ThenBy(m => m.Name, names).ToList();

        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var pageCount = Math.Max(1, (int)Math.Ceiling(sorted.Count / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, pageCount);
        return new FoundFillingStations([.. sorted.Skip((page - 1) * pageSize).Take(pageSize)], sorted.Count, page, pageCount, origin is not null, sorted, stations.Count);
    }
}
