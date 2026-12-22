using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.Features.FillingStations.Queries;

/// <summary>
/// Für die Kachel «Nächste Füllstation» der Platzseite (Story 016, «Platzseite»): die zwei nächsten öffentlichen Stationen
/// im Umkreis von <see cref="FillingStationRules.NearbyRadiusKm"/> km in Luftlinie. Leer, wenn keine so nah liegt.
/// </summary>
public record GetNearbyFillingStationsQuery(double Latitude, double Longitude, string Culture);

internal class GetNearbyFillingStationsHandler(TauchplaetzeDbContext dbContext) : IQueryHandler<GetNearbyFillingStationsQuery, IReadOnlyList<FillingStationListItem>>
{
    public async Task<IReadOnlyList<FillingStationListItem>> Handle(GetNearbyFillingStationsQuery query, CancellationToken ct = default)
    {
        var origin = GeoPoints.Create(query.Latitude, query.Longitude);
        var stations = await dbContext.FillingStations
            .AsNoTracking()
            .Include(s => s.Gases)
            .Include(s => s.Translations)
            .AsSplitQuery()
            .Where(s => s.Status == FillingStationStatus.Published)
            .ToListAsync(ct);

        return [.. stations
            .Select(s => (Station: s, Km: Distance.Km(origin, s.Location)))
            .Where(s => s.Km <= FillingStationRules.NearbyRadiusKm)
            .OrderBy(s => s.Km)
            .Take(FillingStationRules.NearbyCount)
            .Select(s => new FillingStationListItem(
                s.Station.Slug,
                s.Station.Name,
                s.Station.Locality,
                s.Station.Canton?.Trim(),
                s.Station.Operator,
                s.Station.HasOutdoorFilling,
                s.Station.Access,
                FillingStationProjection.GasesOf(s.Station),
                FillingStationProjection.CreditOf(s.Station, query.Culture),
                s.Station.Location.Y,
                s.Station.Location.X,
                Math.Round(s.Km, 1)))];
    }
}
