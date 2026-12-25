using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.FillingStations.Queries;

/// <summary>Die Seite einer öffentlichen Station (Story 016, «Seite pro Füllstation»). <c>null</c>: unbekannt oder nicht öffentlich.</summary>
public record GetFillingStationQuery(string Slug, string Culture);

public record FillingStationGasItem(FillingGas Gas, string? Price);

/// <summary>
/// Eine Station mit allen Angaben. Texte in der Sprache der Seite, sonst auf Deutsch.
/// <see cref="IsStale"/>: Die letzte Prüfung ist älter als ein Jahr oder fehlt. <see cref="HasEmail"/> und <see cref="HasPhone"/>: Die Werte liefert erst <see cref="GetFillingStationContactQuery"/>.
/// <see cref="OpenDays"/>: die Füllzeiten ab heute, leer ohne feste Zeiten. <see cref="OsmUrl"/>: Objekt in OpenStreetMap, wenn Angaben von dort stammen (ODbL).
/// </summary>
public record FillingStationDetail(
    string Slug,
    string Name,
    FillingStationOperator Operator,
    bool HasOutdoorFilling,
    FillingStationAccess Access,
    string? MembershipUrl,
    double Latitude,
    double Longitude,
    string? PostalCode,
    string? Locality,
    string? Canton,
    string? WebsiteUrl,
    string? PriceListUrl,
    string? ContactUrl,
    bool HasEmail,
    bool HasPhone,
    IReadOnlyList<FillingStationGasItem> Gases,
    string? Description,
    string? FillingHours,
    string? ShopHours,
    string? AccessDetails,
    string? Requirements,
    string? Instructions,
    string? Directions,
    SusvCredit Susv,
    string? OsmUrl,
    DateOnly? CheckedAt,
    bool IsStale,
    DateTimeOffset UpdatedAt,
    bool MachineTranslated = false,
    OpeningHours? FillingPlan = null,
    OpeningHours? ShopPlan = null,
    IReadOnlyList<OpenDay>? OpenDays = null);

internal class GetFillingStationHandler(PublicFillingStations publicStations, TimeProvider time) : IQueryHandler<GetFillingStationQuery, FillingStationDetail?>
{
    public async Task<FillingStationDetail?> Handle(GetFillingStationQuery query, CancellationToken ct = default)
    {
        var station = (await publicStations.All(ct)).FirstOrDefault(s => string.Equals(s.Slug, query.Slug, StringComparison.OrdinalIgnoreCase));
        if (station is null)
        {
            return null;
        }

        var today = SwissTime.Today(time);

        string? Text(Func<Data.Entities.FillingStationTranslation, string?> field) => FillingStationProjection.Text(station, query.Culture, field);

        return new FillingStationDetail(
            station.Slug,
            station.Name,
            station.Operator,
            station.HasOutdoorFilling,
            station.Access,
            station.MembershipUrl,
            station.Location.Y,
            station.Location.X,
            station.PostalCode,
            station.Locality,
            station.Canton?.Trim(),
            station.WebsiteUrl,
            station.PriceListUrl,
            station.ContactUrl,
            station.Email is not null,
            station.Phone is not null,
            [.. station.Gases.OrderBy(g => g.Gas).Select(g => new FillingStationGasItem(g.Gas, FillingStationProjection.PriceOf(g, query.Culture)))],
            Text(t => t.SusvDescription),
            Text(t => t.FillingHours),
            station.Operator == FillingStationOperator.Shop ? Text(t => t.ShopHours) : null,
            Text(t => t.AccessDetails),
            Text(t => t.Requirements),
            Text(t => t.Instructions),
            Text(t => t.Directions),
            FillingStationProjection.CreditOf(station, query.Culture),
            station.OsmId is { } osmId ? $"https://www.openstreetmap.org/{osmId}" : null,
            station.CheckedAt,
            FillingStationRules.IsStale(station.CheckedAt, today),
            station.UpdatedAt,
            station.Translations.Any(t => t.Culture == query.Culture && t.IsMachineTranslated),
            OpeningHoursRules.WithoutPastExceptions(station.FillingPlan, today),
            station.Operator == FillingStationOperator.Shop ? OpeningHoursRules.WithoutPastExceptions(station.ShopPlan, today) : null,
            OpeningHoursRules.Upcoming(station.FillingPlan, today));
    }
}
