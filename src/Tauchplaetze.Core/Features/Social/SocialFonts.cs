using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>
/// Die Schriften der App als TTF für SkiaSharp (OFL, Lizenzen in `Fonts/OFL-*.txt`). SkiaSharp liest kein WOFF2 und keine variablen Achsen,
/// darum liegen statische Schnitte neben den Webschriften. Bricolage im Schnitt 72pt, wie der Browser ihn für grosse Titel wählt.
/// </summary>
internal sealed class SocialFonts : IDisposable
{
    /// <summary>Die Dateien in <c>Fonts/</c>: Display, Mono, Sans, Sans SemiBold.</summary>
    public static readonly string[] Files = ["BricolageGrotesque-ExtraBold.ttf", "IBMPlexMono-Regular.ttf", "IBMPlexSans-Regular.ttf", "IBMPlexSans-SemiBold.ttf"];

    public SocialFonts(ILogger<SocialFonts> logger)
    {
        Display = Load(Files[0], logger);
        Mono = Load(Files[1], logger);
        Sans = Load(Files[2], logger);
        SansBold = Load(Files[3], logger);
    }

    /// <summary>Name der eingebetteten Ressource (<c>LogicalName</c> in der <c>.csproj</c>).</summary>
    public static string ResourceName(string file) => $"Social.Fonts.{file}";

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
        foreach (var typeface in new[] { Display, Mono, Sans, SansBold }.Where(t => t != SKTypeface.Default).Distinct())
        {
            typeface.Dispose();
        }
    }

    private static SKTypeface Load(string file, ILogger logger)
    {
        using var stream = typeof(SocialFonts).Assembly.GetManifestResourceStream(ResourceName(file));
        if (stream is not null && SKTypeface.FromStream(stream) is { } typeface)
        {
            return typeface;
        }

        logger.LogWarning("Font {File} missing, social images use the default font", file);
        return SKTypeface.Default;
    }
}
