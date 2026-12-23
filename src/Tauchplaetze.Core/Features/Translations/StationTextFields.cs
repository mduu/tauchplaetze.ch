using Tauchplaetze.Core.Features.Editorial;

namespace Tauchplaetze.Core.Features.Translations;

/// <summary>Texte und Preise einer Füllstation, wie sie zur Übersetzung gehen. Wie bei den Plätzen nur diese Felder mit diesen Längen.</summary>
internal static class StationTextFields
{
    private const string PricePrefix = "price";

    private const int MaxPrices = 10;

    private static readonly (string Name, Func<StationTexts, string?> Get)[] Fields =
    [
        ("fillingHours", t => t.FillingHours),
        ("shopHours", t => t.ShopHours),
        ("accessDetails", t => t.AccessDetails),
        ("requirements", t => t.Requirements),
        ("instructions", t => t.Instructions),
        ("directions", t => t.Directions),
    ];

    /// <summary>Die ausgefüllten Felder, getrimmt. Preise tragen den Namen des Gases.</summary>
    public static IReadOnlyDictionary<string, string> Of(StationTexts texts, IReadOnlyDictionary<string, string> prices) =>
        Texts(texts).Concat(prices.Where(p => !string.IsNullOrWhiteSpace(p.Value)).Select(p => KeyValuePair.Create(PricePrefix + p.Key, p.Value.Trim()))).ToDictionary();

    public static bool AreValid(IReadOnlyDictionary<string, string> fields) =>
        fields.Count > 0
        && fields.Count(f => IsPrice(f.Key)) <= MaxPrices
        && fields.All(f => f.Key.Length <= 30 && f.Key.All(char.IsAsciiLetter)
            && f.Value.Length <= (IsPrice(f.Key) ? FillingStationValidation.MaxPriceLength : FillingStationValidation.MaxTextLength));

    public static StationTexts ToTexts(string culture, IReadOnlyDictionary<string, string> fields) => new(
        culture,
        fields.GetValueOrDefault("fillingHours"),
        fields.GetValueOrDefault("shopHours"),
        fields.GetValueOrDefault("accessDetails"),
        fields.GetValueOrDefault("requirements"),
        fields.GetValueOrDefault("instructions"),
        fields.GetValueOrDefault("directions"),
        true);

    public static IReadOnlyDictionary<string, string> ToPrices(IReadOnlyDictionary<string, string> fields) =>
        fields.Where(f => IsPrice(f.Key)).ToDictionary(f => f.Key[PricePrefix.Length..], f => f.Value);

    /// <summary>Hash der Texte ohne die Preise. Nur die Texte tragen den Vermerk «automatisch übersetzt».</summary>
    public static string HashOf(StationTexts texts) => SiteTextFields.HashOf(texts.Culture, Texts(texts).ToDictionary());

    private static IEnumerable<KeyValuePair<string, string>> Texts(StationTexts texts) =>
        Fields.Where(f => !string.IsNullOrWhiteSpace(f.Get(texts))).Select(f => KeyValuePair.Create(f.Name, f.Get(texts)!.Trim()));

    private static bool IsPrice(string key) => key.StartsWith(PricePrefix, StringComparison.Ordinal);
}
