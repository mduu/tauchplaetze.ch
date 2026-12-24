using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.FillingStations;

internal static class FillingStationProjection
{
    public static SusvCredit CreditOf(FillingStation station, string culture)
    {
        var attribution = FillingStationRules.AttributionOf(station);
        if (attribution == SusvAttribution.None)
        {
            return SusvCredit.None;
        }

        var url = Text(station, culture, t => t.SusvDetailUrl);
        return new SusvCredit(attribution, url);
    }

    /// <summary>Text in der Sprache der Seite, sonst auf Deutsch.</summary>
    public static string? Text(FillingStation station, string culture, Func<FillingStationTranslation, string?> field) =>
        station.Translations.FirstOrDefault(t => t.Culture == culture) is { } own && field(own) is { } value
            ? value
            : station.Translations.FirstOrDefault(t => t.Culture == "de") is { } german ? field(german) : null;

    /// <summary>Preis in der Sprache der Seite, sonst auf Deutsch.</summary>
    public static string? PriceOf(FillingStationGas gas, string culture) => culture switch
    {
        "en" => gas.PriceEn,
        "fr" => gas.PriceFr,
        "it" => gas.PriceIt,
        _ => null,
    } ?? gas.Price;

    public static FillingStationListItem ToListItem(FillingStation station, string culture, double? distanceKm, DateOnly today) => new(
        station.Slug,
        station.Name,
        station.Locality,
        station.Canton?.Trim(),
        station.Operator,
        station.HasOutdoorFilling,
        station.Access,
        GasesOf(station),
        CreditOf(station, culture),
        station.Location.Y,
        station.Location.X,
        distanceKm is { } km ? Math.Round(km, 1) : null,
        OpeningHoursRules.Upcoming(station.FillingPlan, today));

    public static IReadOnlyList<FillingGas> GasesOf(FillingStation station) => [.. station.Gases.Select(g => g.Gas).Order()];
}
