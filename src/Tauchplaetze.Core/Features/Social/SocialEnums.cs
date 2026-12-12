namespace Tauchplaetze.Core.Features.Social;

/// <summary>Art eines automatischen Posts (Story 009).</summary>
public enum SocialPostKind
{
    /// <summary>Story «Bester Platz heute», täglich.</summary>
    Story,

    /// <summary>Feed-Post «Ausblick aufs Wochenende», am Freitag.</summary>
    Weekend,

    /// <summary>Feed-Post am Abend: neue Funktion oder neu beschriebener Platz aus dem Echolot (Story 010).</summary>
    Echolot,

    /// <summary>Feed-Post nach der Bestätigung eines Eintrags des SUSV, auch mehrere pro Tag (Story 013).</summary>
    Susv,
}
