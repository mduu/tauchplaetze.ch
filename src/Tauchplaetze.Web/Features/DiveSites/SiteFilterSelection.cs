using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.DiveSites.Queries;

namespace Tauchplaetze.Web.Features.DiveSites;

/// <summary>
/// Die Filter der Platzlisten aus der URL, gleich in Verzeichnis und Gewässer, damit Links sich teilen lassen:
/// `f` (Eigenschaften), `schwierigkeit`, `stroemung`, `leben`, `wand`, `umgebung`, `tiefe`. Unbekannte Werte fallen weg.
/// Alte Links mit `f=wall` und `f=beginner` gelten als Steilwand ab 3 und Schwierigkeit Einsteiger.
/// </summary>
public sealed record SiteFilterSelection(IReadOnlySet<SiteTrait> Traits, RatingFilter Ratings)
{
    /// <summary>Die Eigenschaften als Chips. Steilwand und Einsteiger sind Auswahllisten.</summary>
    public static readonly IReadOnlyList<SiteTrait> Chips = [SiteTrait.Wreck, SiteTrait.Training, SiteTrait.River, SiteTrait.Cave, SiteTrait.Inclusive];

    public static readonly Dictionary<string, DifficultyBand> Difficulties = new()
    {
        ["einsteiger"] = DifficultyBand.Beginner,
        ["fortgeschrittene"] = DifficultyBand.Advanced,
        ["erfahrene"] = DifficultyBand.Expert,
    };

    public static readonly Dictionary<string, CurrentBand> Currents = new()
    {
        ["schwach"] = CurrentBand.Weak,
        ["maessig"] = CurrentBand.Moderate,
        ["stark"] = CurrentBand.Strong,
    };

    public static readonly Dictionary<string, DepthBand> Depths = new()
    {
        ["20"] = DepthBand.UpTo20,
        ["40"] = DepthBand.UpTo40,
        ["tief"] = DepthBand.Deeper,
    };

    /// <summary>Die Mindestwerte der Qualitäts-Skalen zur Auswahl.</summary>
    public static readonly IReadOnlyList<byte> Minimums = [2, 3, 4];

    private static readonly Dictionary<string, SiteTrait> TraitKeys = new()
    {
        ["wreck"] = SiteTrait.Wreck,
        ["training"] = SiteTrait.Training,
        ["river"] = SiteTrait.River,
        ["cave"] = SiteTrait.Cave,
        ["inclusive"] = SiteTrait.Inclusive,
    };

    public bool IsEmpty => Traits.Count == 0 && Ratings.IsEmpty;

    public int Count => Traits.Count + new object?[] { Ratings.Difficulty, Ratings.Current, Ratings.MarineLife, Ratings.Wall, Ratings.Surroundings, Ratings.Depth }.Count(v => v is not null);

    public static string TraitKey(SiteTrait trait) => TraitKeys.First(k => k.Value == trait).Key;

    public static SiteFilterSelection From(string uri)
    {
        var query = QueryHelpers.ParseQuery(new Uri(uri).Query);
        var keys = Values(query, "f");
        var difficulty = Lookup(Difficulties, query, "schwierigkeit") ?? (keys.Contains("beginner") ? DifficultyBand.Beginner : null);
        var wall = Minimum(query, "wand") ?? (keys.Contains("wall") ? (byte)3 : null);
        return new SiteFilterSelection(
            new HashSet<SiteTrait>(keys.Where(TraitKeys.ContainsKey).Select(k => TraitKeys[k])),
            new RatingFilter(difficulty, Lookup(Currents, query, "stroemung"), Minimum(query, "leben"), wall, Minimum(query, "umgebung"), Lookup(Depths, query, "tiefe")));
    }

    /// <summary>Die Filter als Query-Parameter, für Links wie die Seiten.</summary>
    public IEnumerable<KeyValuePair<string, string>> Query()
    {
        foreach (var trait in Chips.Where(Traits.Contains))
        {
            yield return new("f", TraitKey(trait));
        }

        if (Key(Difficulties, Ratings.Difficulty) is { } difficulty)
        {
            yield return new("schwierigkeit", difficulty);
        }

        if (Key(Currents, Ratings.Current) is { } current)
        {
            yield return new("stroemung", current);
        }

        foreach (var (name, value) in new[] { ("leben", Ratings.MarineLife), ("wand", Ratings.Wall), ("umgebung", Ratings.Surroundings) })
        {
            if (value is { } minimum)
            {
                yield return new(name, minimum.ToString(CultureInfo.InvariantCulture));
            }
        }

        if (Key(Depths, Ratings.Depth) is { } depth)
        {
            yield return new("tiefe", depth);
        }
    }

    public static string? Key<T>(Dictionary<string, T> keys, T? value) where T : struct =>
        value is null ? null : keys.First(k => EqualityComparer<T>.Default.Equals(k.Value, value.Value)).Key;

    private static string[] Values(Dictionary<string, StringValues> query, string name) =>
        query.TryGetValue(name, out var values) ? [.. values.OfType<string>()] : [];

    private static T? Lookup<T>(Dictionary<string, T> keys, Dictionary<string, StringValues> query, string name) where T : struct =>
        Values(query, name).FirstOrDefault() is { } key && keys.TryGetValue(key, out var value) ? value : null;

    private static byte? Minimum(Dictionary<string, StringValues> query, string name) =>
        byte.TryParse(Values(query, name).FirstOrDefault(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) && Minimums.Contains(value) ? value : null;
}
