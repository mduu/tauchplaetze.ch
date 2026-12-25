using System.Text.Json.Serialization;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>
/// Der ganze Inhalt einer Füllstation, wie die Redaktion ihn bearbeitet. Eine Version speichert genau diesen Inhalt.
/// Nicht dabei: Slug, Kanton, Datum der Prüfung und der Stand des SUSV.
/// </summary>
/// <param name="SusvAttributionRemoved">Ändert nur ein Admin (Story 016, «Vermerk entfernen»).</param>
public record FillingStationContent(
    string Name,
    FillingStationOperator Operator,
    bool HasOutdoorFilling,
    FillingStationAccess Access,
    string? MembershipUrl,
    double Latitude,
    double Longitude,
    string? PostalCode,
    string? Locality,
    string? WebsiteUrl,
    string? PriceListUrl,
    string? Phone,
    IReadOnlyList<StationGasContent> Gases,
    IReadOnlyList<StationTexts> Translations,
    bool SusvAttributionRemoved = false,
    IReadOnlyList<MediaUse>? Media = null,
    Guid? HeroMediaId = null,
    OpeningHours? FillingPlan = null,
    OpeningHours? ShopPlan = null,
    string? ContactUrl = null,
    string? Email = null)
{
    [JsonIgnore]
    public IReadOnlyList<MediaUse> MediaList => Media ?? [];
}

public record StationGasContent(FillingGas Gas, IReadOnlyList<StationPriceText> Prices);

public record StationPriceText(string Culture, string? Text);

public record StationTexts(
    string Culture,
    string? FillingHours,
    string? ShopHours,
    string? AccessDetails,
    string? Requirements,
    string? Instructions,
    string? Directions,
    bool IsMachineTranslated = false);
