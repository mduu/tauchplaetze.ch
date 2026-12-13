namespace Tauchplaetze.Core.Features.WaterBodies;

/// <summary>
/// Steckbrief eines Gewässers aus Wikidata (CC0), einmal geprüft übernommen in `Seed/water-bodies.json` (Story 014).
/// Fehlt eine Angabe, ist sie unbekannt.
/// </summary>
public record WaterBodyFacts(
    string? WikidataId = null,
    int? MaxDepth = null,
    decimal? AreaKm2 = null,
    bool Reservoir = false,
    int? DammedYear = null,
    LocalizedName? Dam = null,
    IReadOnlyList<LocalizedName>? Inflows = null,
    IReadOnlyList<LocalizedName>? Outflows = null,
    IReadOnlyDictionary<string, string>? Wikipedia = null)
{
    /// <summary>Der Artikel in der Sprache, sonst auf Deutsch. <c>null</c> ohne Artikel.</summary>
    public string? WikipediaUrl(string culture)
    {
        if (Wikipedia is null)
        {
            return null;
        }

        var language = Wikipedia.ContainsKey(culture) ? culture : "de";
        return Wikipedia.TryGetValue(language, out var title)
            ? $"https://{language}.wikipedia.org/wiki/{Uri.EscapeDataString(title.Replace(' ', '_'))}"
            : null;
    }
}

/// <summary>Ein Name in den vier Sprachen der Website.</summary>
public record LocalizedName(string De, string En, string Fr, string It)
{
    public string In(string culture) => culture switch
    {
        "en" => En,
        "fr" => Fr,
        "it" => It,
        _ => De,
    };
}

/// <summary>Der Grund eines Gewässers, wie ihn Taucher antreffen. Mehrere zusammen möglich. Pflegt die Moderation.</summary>
[Flags]
public enum WaterBodyBottom
{
    None = 0,

    Wall = 1,

    Slope = 2,

    Flat = 4,

    Rock = 8,

    Gravel = 16,

    Mud = 32,

    Plants = 64,
}
