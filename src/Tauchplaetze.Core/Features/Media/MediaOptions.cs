namespace Tauchplaetze.Core.Features.Media;

/// <summary>Konfiguration der Fotos (Abschnitt `Media`).</summary>
public class MediaOptions
{
    public const string Section = "Media";

    /// <summary>Basis der öffentlichen Bild-URLs, ein eigener Host vor der App, ohne Pfad. Die Adresse ist immer `{Basis}/media/{id}/{datei}`. Ohne Wert relativ zur Website.</summary>
    public Uri? PublicBaseUri { get; set; }

    /// <summary>Private Fotos, die keine Version verwendet, verschwinden nach so vielen Tagen (`cms.md`, «Medien»).</summary>
    public int PurgeAfterDays { get; set; } = 30;
}
