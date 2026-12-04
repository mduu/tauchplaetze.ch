using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>
/// Die Schriften der App als TTF für SkiaSharp (OFL, `Fonts/OFL.txt`). SkiaSharp liest kein WOFF2 und keine variablen Achsen,
/// darum liegen statische Schnitte neben den Webschriften. Fehlt eine Datei, zeichnet der Job mit der Standardschrift und loggt eine Warnung.
/// </summary>
internal sealed class SocialFonts : IDisposable
{
    public SocialFonts(ILogger<SocialFonts> logger)
    {
        Display = Load("BricolageGrotesque-ExtraBold.ttf", logger);
        Mono = Load("IBMPlexMono-Regular.ttf", logger);
        Sans = Load("IBMPlexSans-Regular.ttf", logger);
        SansBold = Load("IBMPlexSans-SemiBold.ttf", logger);
    }

    /// <summary>Bricolage Grotesque ExtraBold: Namen und Zahlen.</summary>
    public SKTypeface Display { get; }

    /// <summary>IBM Plex Mono: Labels in Grossbuchstaben.</summary>
    public SKTypeface Mono { get; }

    /// <summary>IBM Plex Sans: Text.</summary>
    public SKTypeface Sans { get; }

    /// <summary>IBM Plex Sans SemiBold: Werte.</summary>
    public SKTypeface SansBold { get; }

    public void Dispose()
    {
        Display.Dispose();
        Mono.Dispose();
        Sans.Dispose();
        SansBold.Dispose();
    }

    private static SKTypeface Load(string file, ILogger logger)
    {
        using var stream = typeof(SocialFonts).Assembly.GetManifestResourceStream($"Social.Fonts.{file}");
        if (stream is not null && SKTypeface.FromStream(stream) is { } typeface)
        {
            return typeface;
        }

        logger.LogWarning("Font {File} missing, social images use the default font", file);
        return SKTypeface.Default;
    }
}
