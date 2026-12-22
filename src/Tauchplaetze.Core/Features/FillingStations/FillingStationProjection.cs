using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.FillingStations;

/// <summary>Bildet Stationen für die öffentlichen Seiten ab.</summary>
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

    public static IReadOnlyList<FillingGas> GasesOf(FillingStation station) => [.. station.Gases.Select(g => g.Gas).Order()];
}
