using NetTopologySuite.Geometries;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Eine Füllanlage für Tauchflaschen (Story 016, `datastructure.md`, «FillingStation»).</summary>
internal class FillingStation
{
    public Guid Id { get; set; }

    public required string Slug { get; set; }

    public required string Name { get; set; }

    public FillingStationOperator Operator { get; set; }

    public bool HasOutdoorFilling { get; set; }

    public FillingStationAccess Access { get; set; }

    public string? MembershipUrl { get; set; }

    public required Point Location { get; set; }

    public string? PostalCode { get; set; }

    public string? Locality { get; set; }

    /// <summary>Kürzel des Kantons. <c>null</c>: unbekannt oder ausserhalb der Schweiz.</summary>
    public string? Canton { get; set; }

    public string? WebsiteUrl { get; set; }

    public string? PriceListUrl { get; set; }

    /// <summary>Kontaktseite des Betreibers. Schliesst <see cref="Email"/> und <see cref="Phone"/> aus.</summary>
    public string? ContactUrl { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    /// <summary>Öffnungszeiten der Füllanlage in fester Form. <c>null</c>: nicht erfasst.</summary>
    public OpeningHours? FillingPlan { get; set; }

    public OpeningHours? ShopPlan { get; set; }

    /// <summary>Titelbild der freigegebenen Version.</summary>
    public Guid? HeroMediaId { get; set; }

    public int? SusvId { get; set; }

    /// <summary>Objekt in OpenStreetMap, etwa «node/123». Angaben daraus stehen unter der ODbL.</summary>
    public string? OsmId { get; set; }

    /// <summary>Stand des SUSV beim letzten Abgleich. Weicht die Station davon ab, hat die Redaktion das Feld geändert.</summary>
    public string? SusvName { get; set; }

    public string? SusvLocality { get; set; }

    public string? SusvWebsiteUrl { get; set; }

    public FillingStationAccess? SusvAccess { get; set; }

    public Point? SusvLocation { get; set; }

    public string? SusvPostalCode { get; set; }

    public string? SusvPhone { get; set; }

    public FillingStationOperator? SusvOperator { get; set; }

    public bool? SusvNitrox { get; set; }

    public bool? SusvOutdoorFilling { get; set; }

    /// <summary>Letzter Abgleich, der den Eintrag beim SUSV fand.</summary>
    public DateTimeOffset? SusvSyncedAt { get; set; }

    /// <summary>Fehlt der Eintrag so viele Abgleiche in Folge, gilt er beim SUSV als entfernt.</summary>
    public byte SusvMissedRuns { get; set; }

    public DateTimeOffset? SusvRemovedAt { get; set; }

    /// <summary>Nur ein Admin setzt es (Story 016, «Vermerk entfernen»).</summary>
    public bool SusvAttributionRemoved { get; set; }

    public FillingStationStatus Status { get; set; }

    /// <summary>Gehört zum Erstbestand. Erscheint nicht auf Instagram.</summary>
    public bool IsInitialStock { get; set; }

    public DateTimeOffset? FirstPublishedAt { get; set; }

    /// <summary>Freigabe der ersten Version mit Angaben zum Füllen (`cms.md`, «Erste Beschreibung»).</summary>
    public DateTimeOffset? FirstDescribedAt { get; set; }

    /// <summary>Letzte Prüfung von Preisen und Öffnungszeiten.</summary>
    public DateOnly? CheckedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public List<FillingStationGas> Gases { get; set; } = [];

    public List<FillingStationTranslation> Translations { get; set; } = [];
}

internal class FillingStationGas
{
    public Guid StationId { get; set; }

    public FillingGas Gas { get; set; }

    /// <summary>Preis als Text auf Deutsch, etwa «CHF 8.– pro Flasche bis 12 l».</summary>
    public string? Price { get; set; }

    public string? PriceEn { get; set; }

    public string? PriceFr { get; set; }

    public string? PriceIt { get; set; }
}

/// <summary>Texte einer Station in einer Sprache.</summary>
internal class FillingStationTranslation
{
    public Guid StationId { get; set; }

    public required string Culture { get; set; }

    /// <summary>Text des SUSV zur Station.</summary>
    public string? SusvDescription { get; set; }

    public string? SusvDetailUrl { get; set; }

    public string? FillingHours { get; set; }

    public string? ShopHours { get; set; }

    public string? AccessDetails { get; set; }

    public string? Requirements { get; set; }

    public string? Instructions { get; set; }

    public string? Directions { get; set; }

    public bool IsMachineTranslated { get; set; }
}
