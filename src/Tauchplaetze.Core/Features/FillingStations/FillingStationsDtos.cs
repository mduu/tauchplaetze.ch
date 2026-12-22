namespace Tauchplaetze.Core.Features.FillingStations;

/// <summary>Vermerk des SUSV mit Link auf den Eintrag bei susv.ch, in der Sprache der Seite, sonst auf Deutsch.</summary>
public record SusvCredit(SusvAttribution Attribution, string? Url)
{
    public static readonly SusvCredit None = new(SusvAttribution.None, null);
}

/// <summary>Eine Station in Liste und Karte. <see cref="DistanceKm"/> nur mit Standort.</summary>
public record FillingStationListItem(
    string Slug,
    string Name,
    string? Locality,
    string? Canton,
    FillingStationOperator Operator,
    bool HasOutdoorFilling,
    FillingStationAccess Access,
    IReadOnlyList<FillingGas> Gases,
    SusvCredit Susv,
    double Latitude,
    double Longitude,
    double? DistanceKm);
