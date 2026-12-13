namespace Tauchplaetze.Core.Features.DiveSites;

/// <summary>
/// Auswahl nach Bewertungen und Tiefe in Verzeichnis und Gewässer. <c>null</c> heisst «alle».
/// Ein Platz ohne den Wert fällt bei einer Auswahl weg: unbekannt passt nicht.
/// <see cref="MarineLife"/>, <see cref="Wall"/> und <see cref="Surroundings"/> sind Mindestwerte (1 bis 5).
/// </summary>
public record RatingFilter(
    DifficultyBand? Difficulty = null,
    CurrentBand? Current = null,
    byte? MarineLife = null,
    byte? Wall = null,
    byte? Surroundings = null,
    DepthBand? Depth = null)
{
    public bool IsEmpty => this == new RatingFilter();

    internal bool Matches(RatedSite site) =>
        (Difficulty is null || SiteSymbolRules.Band(site.Difficulty) == Difficulty)
        && (Current is null || Band(site.Current) == Current)
        && AtLeast(site.MarineLife, MarineLife)
        && AtLeast(site.Wall, Wall)
        && AtLeast(site.Surroundings, Surroundings)
        && (Depth is null || site.MaxDepth is { } depth && Depth switch
        {
            DepthBand.UpTo20 => depth <= 20,
            DepthBand.UpTo40 => depth <= 40,
            _ => depth > 40,
        });

    private static bool AtLeast(byte? value, byte? minimum) => minimum is null || value >= minimum;

    private static CurrentBand? Band(byte? current) => current switch
    {
        1 or 2 => CurrentBand.Weak,
        3 => CurrentBand.Moderate,
        4 or 5 => CurrentBand.Strong,
        _ => null,
    };
}

/// <summary>Strömung als Stufe: keine oder schwach (Bewertung 1 und 2), mässig (3), stark (4 und 5).</summary>
public enum CurrentBand
{
    Weak = 1,

    Moderate = 2,

    Strong = 3,
}

/// <summary>Maximale Tiefe: bis 20 m, bis 40 m, tiefer als 40 m.</summary>
public enum DepthBand
{
    UpTo20 = 1,

    UpTo40 = 2,

    Deeper = 3,
}

/// <summary>Die Werte eines Platzes für den <see cref="RatingFilter"/>.</summary>
internal record RatedSite(byte? Difficulty, byte? Current, byte? MarineLife, byte? Wall, byte? Surroundings, int? MaxDepth);
