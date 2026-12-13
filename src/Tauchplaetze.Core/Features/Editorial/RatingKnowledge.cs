using System.Text.Json;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>
/// Bewertungen bekannter Plätze aus dem Wissen von Claude, mit Begründung (Story 015, Entscheid Marc 13.12.2026).
/// Die Moderation prüft jeden Wert auf `/admin/erstbewertung`. Ein Eintrag ersetzt den Vorschlag der Regel für dasselbe Feld.
/// </summary>
internal static class RatingKnowledge
{
    private const string ResourceName = "Tauchplaetze.Core.Features.Editorial.Seed.rating-knowledge.json";

    private static readonly Lazy<IReadOnlyDictionary<string, KnownRatings>> Entries = new(Read);

    public static IReadOnlyList<RatingSuggestion> Apply(string slug, IReadOnlyList<RatingSuggestion> suggestions)
    {
        if (!Entries.Value.TryGetValue(slug, out var known))
        {
            return suggestions;
        }

        var fromKnowledge = Suggestions(known).ToList();
        return [.. suggestions.Where(s => fromKnowledge.All(k => k.Field != s.Field)).Concat(fromKnowledge).OrderBy(s => s.Field)];
    }

    private static IEnumerable<RatingSuggestion> Suggestions(KnownRatings known)
    {
        (RatingField Field, byte? Value)[] values =
            [(RatingField.Difficulty, known.Difficulty), (RatingField.Wall, known.Wall), (RatingField.Current, known.Current), (RatingField.Wrecks, known.Wrecks), (RatingField.Cave, known.Cave ? (byte)1 : null)];
        return values.Where(v => v.Value is not null).Select(v => new RatingSuggestion(v.Field, v.Value!.Value, RatingReason.Knowledge, !known.Unsure, known.Note));
    }

    private static IReadOnlyDictionary<string, KnownRatings> Read()
    {
        using var stream = typeof(RatingKnowledge).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Ressource {ResourceName} fehlt.");
        return (JsonSerializer.Deserialize<List<KnownRatings>>(stream, JsonSerializerOptions.Web) ?? []).ToDictionary(k => k.Slug);
    }

    private sealed record KnownRatings(string Slug, byte? Difficulty, byte? Wall, byte? Current, byte? Wrecks, bool Cave, string Note, bool Unsure);
}
