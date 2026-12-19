namespace Tauchplaetze.Core.Features.Media;

/// <summary>Bildgrössen und Dateinamen eines Fotos (`cms.md`, «Medien»).</summary>
public static class MediaFiles
{
    /// <summary>Höchstens so gross darf eine hochgeladene Datei sein.</summary>
    public const long MaxBytes = 25 * 1024 * 1024;

    /// <summary>Breiten der Bildgrössen in Pixel.</summary>
    public static readonly int[] Widths = [480, 960, 1600, 2400];

    /// <summary>
    /// Die Breiten, die es für ein Foto gibt: alle kleineren Standardbreiten und die eigene Breite, höchstens 2400 px.
    /// Kein Foto wird vergrössert.
    /// </summary>
    public static IReadOnlyList<int> WidthsFor(int width) =>
        [.. Widths.Where(w => w < width).Append(Math.Min(width, Widths[^1])).Distinct().Order()];

    /// <summary>Pfad, unter dem die App die öffentlichen Bildgrössen ausliefert: `/media/{id}/{datei}`.</summary>
    public const string PublicPath = "/media";

    /// <summary>Dateiname einer Bildgrösse.</summary>
    public static string Rendition(int width) => $"{width}.webp";

    /// <summary>Der Name ist eine Bildgrösse (`{breite}.webp`, höchstens 2400). Alles andere, auch das Original, liefert die App nie öffentlich aus.</summary>
    public static bool IsRendition(string name) =>
        name.EndsWith(".webp", StringComparison.Ordinal)
        && int.TryParse(name[..^5], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var width)
        && width > 0 && width <= Widths[^1] && Rendition(width) == name;

    /// <summary>MIME-Type nach Dateiendung.</summary>
    public static string ContentTypeOf(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".webp" => "image/webp",
        ".png" => "image/png",
        _ => "image/jpeg",
    };
}
