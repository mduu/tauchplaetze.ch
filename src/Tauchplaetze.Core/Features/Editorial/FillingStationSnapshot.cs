using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Speicherformat einer Version einer Füllstation: der Inhalt als JSON mit `snapshotVersion` (ADR-008).</summary>
/// <remarks>Neue Felder nur optional anhängen. Ihr Standardwert fehlt im JSON, damit der Hash alter Versionen «keine Änderung» erkennt.</remarks>
internal static class FillingStationSnapshot
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static byte[] ToJson(FillingStationContent content)
    {
        var node = JsonSerializer.SerializeToNode(Normalize(content), JsonOptions)!.AsObject();
        node["snapshotVersion"] = CurrentVersion;
        return JsonSerializer.SerializeToUtf8Bytes(node, JsonOptions);
    }

    public static FillingStationContent FromJson(byte[] json) => JsonSerializer.Deserialize<FillingStationContent>(json, JsonOptions)!;

    /// <summary>Gleicher Inhalt ergibt dasselbe JSON: ohne Leerraum am Rand, leere Texte weg, Gase und Sprachen in fester Reihenfolge.</summary>
    public static FillingStationContent Normalize(FillingStationContent content) => content with
    {
        Name = content.Name.Trim(),
        Latitude = FillingStations.FillingStationRules.Coordinate(content.Latitude),
        Longitude = FillingStations.FillingStationRules.Coordinate(content.Longitude),
        MembershipUrl = Clean(content.MembershipUrl),
        PostalCode = Clean(content.PostalCode),
        Locality = Clean(content.Locality),
        WebsiteUrl = Clean(content.WebsiteUrl),
        PriceListUrl = Clean(content.PriceListUrl),
        ContactUrl = Clean(content.ContactUrl),
        Email = Clean(content.Email),
        Phone = Clean(content.Phone),
        Gases = [.. content.Gases.OrderBy(g => g.Gas).Select(g => g with
        {
            Prices = [.. g.Prices.Select(p => p with { Text = Clean(p.Text) }).Where(p => p.Text is not null).OrderBy(p => p.Culture, StringComparer.Ordinal)],
        })],
        Translations = [.. content.Translations.Select(Clean).Where(HasText).OrderBy(t => t.Culture, StringComparer.Ordinal)],
        Media = content.MediaList.Count > 0 ? content.MediaList : null,
        FillingPlan = FillingStations.OpeningHoursRules.Normalize(content.FillingPlan),
        ShopPlan = FillingStations.OpeningHoursRules.Normalize(content.ShopPlan),
    };

    private static StationTexts Clean(StationTexts texts) => texts with
    {
        FillingHours = Clean(texts.FillingHours),
        ShopHours = Clean(texts.ShopHours),
        AccessDetails = Clean(texts.AccessDetails),
        Requirements = Clean(texts.Requirements),
        Instructions = Clean(texts.Instructions),
        Directions = Clean(texts.Directions),
    };

    private static bool HasText(StationTexts texts) =>
        (texts.FillingHours ?? texts.ShopHours ?? texts.AccessDetails ?? texts.Requirements ?? texts.Instructions ?? texts.Directions) is not null;

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
