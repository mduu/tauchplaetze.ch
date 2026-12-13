using System.Text.RegularExpressions;
using Tauchplaetze.Core.Features.Terrain;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Bewertung, die eine Schätzung vorschlagen kann.</summary>
public enum RatingField
{
    Difficulty,

    Wall,

    Current,

    Wrecks,

    Cave,
}

/// <summary>Woraus ein Vorschlag stammt (Story 015). Die Seite der Redaktion zeigt den Grund zum Wert.</summary>
public enum RatingReason
{
    /// <summary>Fluss: Strömung, je nach Wasserstand stark.</summary>
    River,

    /// <summary>See: in der Regel keine Strömung.</summary>
    Lake,

    /// <summary>30 m Tiefe sehr nahe am Platz.</summary>
    DeepAtShore,

    /// <summary>30 m Tiefe nahe am Platz.</summary>
    DeepNearShore,

    /// <summary>Viel steiler Seegrund im Umkreis.</summary>
    SteepSlopes,

    /// <summary>Etwas steiler Seegrund im Umkreis.</summary>
    SomeSteepSlopes,

    /// <summary>Flacher oder sanfter Seegrund.</summary>
    GentleSlope,

    /// <summary>See ab 1000 m ü. M.: Tauchen in der Höhe braucht eine Ausbildung.</summary>
    Altitude,

    /// <summary>Ein Wort im Namen oder in der Beschreibung, etwa «Wrack» oder «Höhle».</summary>
    Keyword,

    /// <summary>Wissen von Claude über einen bekannten Platz, mit Begründung (`Seed/rating-knowledge.json`).</summary>
    Knowledge,
}

/// <summary>Ein vorgeschlagener Wert. <see cref="Recommended"/>: auf der Seite vorausgewählt. <see cref="Note"/> nur bei <see cref="RatingReason.Knowledge"/>.</summary>
public record RatingSuggestion(RatingField Field, byte Value, RatingReason Reason, bool Recommended, string? Note = null);

/// <summary>Was die Schätzung über einen Platz weiss.</summary>
public record RatingInput(WaterBodyType WaterType, int? Elevation, TerrainShape? Shape, IReadOnlyList<string> Texts);

/// <summary>Schätzt Bewertungen aus Gewässer und Seegrund (Story 015, `dive-site.md`, «Erstbewertung»).</summary>
public static partial class RatingEstimate
{
    /// <summary>Ab dieser Höhe des Seespiegels gilt Höhentauchen (höher als «Bergsee» ab 700 m im Glossar).</summary>
    public const int AltitudeFrom = 1000;

    /// <summary>Bis zu diesem Abstand zu 30 m Tiefe gilt die Tiefe als «sehr nahe».</summary>
    public const int DeepAtShoreMetres = 12;

    /// <summary>Bis zu diesem Abstand zu 30 m Tiefe gilt die Tiefe als «nahe».</summary>
    public const int DeepNearShoreMetres = 40;

    /// <summary>Ab diesem Anteil steilen Seegrunds gilt der Platz als Wand.</summary>
    public const double SteepShare = 0.05;

    /// <summary>Ab diesem Anteil steilen Seegrunds gilt der Platz als steiler Hang.</summary>
    public const double SomeSteepShare = 0.01;

    public static IReadOnlyList<RatingSuggestion> For(RatingInput input)
    {
        var suggestions = new List<RatingSuggestion>();
        if (Difficulty(input) is { } difficulty)
        {
            suggestions.Add(difficulty);
        }

        if (input.WaterType == WaterBodyType.Lake && input.Shape is { } shape)
        {
            suggestions.Add(Wall(shape));
        }

        suggestions.Add(input.WaterType == WaterBodyType.River
            ? new RatingSuggestion(RatingField.Current, 4, RatingReason.River, true)
            : new RatingSuggestion(RatingField.Current, 1, RatingReason.Lake, true));

        if (input.Texts.Any(t => WreckWord().IsMatch(t)))
        {
            suggestions.Add(new RatingSuggestion(RatingField.Wrecks, 3, RatingReason.Keyword, false));
        }

        if (input.Texts.Any(t => CaveWord().IsMatch(t)))
        {
            suggestions.Add(new RatingSuggestion(RatingField.Cave, 1, RatingReason.Keyword, false));
        }

        return suggestions;
    }

    private static RatingSuggestion? Difficulty(RatingInput input)
    {
        if (input.WaterType == WaterBodyType.River)
        {
            return new RatingSuggestion(RatingField.Difficulty, 4, RatingReason.River, true);
        }

        var byShape = input.Shape is { } shape ? ByShape(shape) : null;
        if (input.Elevation >= AltitudeFrom && byShape is not { Value: >= 3 })
        {
            return new RatingSuggestion(RatingField.Difficulty, 3, RatingReason.Altitude, true);
        }

        return byShape;
    }

    private static RatingSuggestion ByShape(TerrainShape shape) => shape switch
    {
        { DistanceTo30: <= DeepAtShoreMetres } => new RatingSuggestion(RatingField.Difficulty, 4, RatingReason.DeepAtShore, true),
        { DistanceTo30: <= DeepNearShoreMetres } => new RatingSuggestion(RatingField.Difficulty, 3, RatingReason.DeepNearShore, true),
        { SteepShare: >= SteepShare } => new RatingSuggestion(RatingField.Difficulty, 3, RatingReason.SteepSlopes, true),
        _ => new RatingSuggestion(RatingField.Difficulty, 2, RatingReason.GentleSlope, true),
    };

    private static RatingSuggestion Wall(TerrainShape shape) => shape.SteepShare switch
    {
        >= SteepShare => new RatingSuggestion(RatingField.Wall, 4, RatingReason.SteepSlopes, true),
        >= SomeSteepShare => new RatingSuggestion(RatingField.Wall, 3, RatingReason.SomeSteepSlopes, true),
        _ => new RatingSuggestion(RatingField.Wall, 2, RatingReason.GentleSlope, true),
    };

    [GeneratedRegex(@"wrack|wreck|épave|epave|relitto", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WreckWord();

    [GeneratedRegex(@"höhle|hoehle|grott|caverne|\bcave\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CaveWord();
}
