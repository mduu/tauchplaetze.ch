namespace Tauchplaetze.Core.Features.FillingStations;

/// <summary>Wer die Füllanlage betreibt (Story 016, «Betreiber»).</summary>
public enum FillingStationOperator
{
    Shop,
    Club,

    /// <summary>Weder Shop noch Club, etwa ein Wassersportzentrum.</summary>
    Other,
}

/// <summary>Wer füllen darf.</summary>
public enum FillingStationAccess
{
    /// <summary>Noch nicht bekannt. Die Redaktion ergänzt.</summary>
    Unknown,
    Public,
    MembersOnly,
}

/// <summary>Gase einer Füllanlage. Die Reihenfolge ist die Reihenfolge der Anzeige.</summary>
public enum FillingGas
{
    Air,
    Nitrox,
    Trimix,
    Oxygen,
    Argon,
}

public enum FillingStationStatus
{
    Published,

    /// <summary>Noch ohne freigegebene Version, etwa ein neuer Eintrag des SUSV vor der Bestätigung.</summary>
    Draft,

    /// <summary>Nicht mehr öffentlich oder bei der Durchsicht verworfen. Der Abgleich schlägt die Station nicht neu vor.</summary>
    Archived,
}

/// <summary>Wortlaut des Vermerks des SUSV (Story 016, «Wortlaut nach Herkunft»).</summary>
public enum SusvAttribution
{
    /// <summary>Kein Vermerk: nicht vom SUSV, oder ein Admin hat ihn entfernt.</summary>
    None,

    /// <summary>Name, Ort, Website und Zugang wie vom SUSV geliefert.</summary>
    FromSusv,

    /// <summary>Die Redaktion hat eines dieser Felder geändert.</summary>
    BasedOnSusv,
}
