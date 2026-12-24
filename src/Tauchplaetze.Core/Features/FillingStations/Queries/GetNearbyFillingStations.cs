using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.FillingStations.Queries;

/// <summary>
/// Für die Kachel «Nächste Füllstation» der Platzseite (Story 016, «Platzseite»): die zwei nächsten öffentlichen Stationen
/// im Umkreis von <see cref="FillingStationRules.NearbyRadiusKm"/> km in Luftlinie. Leer, wenn keine so nah liegt.
/// </summary>
public record GetNearbyFillingStationsQuery(double Latitude, double Longitude, string Culture);

internal class GetNearbyFillingStationsHandler(PublicFillingStations publicStations, TimeProvider time) : IQueryHandler<GetNearbyFillingStationsQuery, IReadOnlyList<FillingStationListItem>>
{
    public async Task<IReadOnlyList<FillingStationListItem>> Handle(GetNearbyFillingStationsQuery query, CancellationToken ct = default)
    {
        var origin = GeoPoints.Create(query.Latitude, query.Longitude);
        var stations = await publicStations.All(ct);
        var today = SwissTime.Today(time);
        return [.. stations
            .Select(s => (Station: s, Km: Distance.Km(origin, s.Location)))
            .Where(s => s.Km <= FillingStationRules.NearbyRadiusKm)
            .OrderBy(s => s.Km)
            .Take(FillingStationRules.NearbyCount)
            .Select(s => FillingStationProjection.ToListItem(s.Station, query.Culture, s.Km, today))];
    }
}
