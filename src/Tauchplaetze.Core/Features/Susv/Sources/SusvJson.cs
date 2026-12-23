using System.Globalization;
using System.Text.Json;

namespace Tauchplaetze.Core.Features.Susv.Sources;

/// <summary>Gemeinsame Helfer der Parser für die Karten des SUSV: Ändert der SUSV das Format, braucht es eine Korrektur.</summary>
internal static class SusvJson
{
    public static JsonElement? FindEntries(JsonElement root) => root.ValueKind switch
    {
        JsonValueKind.Array => root,
        JsonValueKind.Object when Property(root, "content") is { ValueKind: JsonValueKind.Object } content && Property(content, "entries") is { ValueKind: JsonValueKind.Array } entries => entries,
        JsonValueKind.Object when Property(root, "entries") is { ValueKind: JsonValueKind.Array } entries => entries,
        _ => null,
    };

    /// <summary>Grosszügig um die Schweiz: Ein Punkt ausserhalb ist ein Fehler der Quelle, etwa vertauschte Koordinaten.</summary>
    public static bool InSwitzerland(double latitude, double longitude) => latitude is > 45.6 and < 48.0 && longitude is > 5.8 and < 10.7;

    /// <summary>Nur Links auf die Seite des SUSV. Ein relativer Link gilt ab der Basis.</summary>
    public static string? SusvLink(string? value, Uri baseUri, int maxLength) =>
        value is not null && Uri.TryCreate(baseUri, value, out var uri) && uri.Scheme == Uri.UriSchemeHttps && SusvRules.IsOwnHost(uri, baseUri)
            && uri.ToString() is { } link && link.Length <= maxLength ? link : null;

    public static JsonElement? Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;

    public static string? Text(JsonElement? element) =>
        element is { ValueKind: JsonValueKind.String } value && value.GetString() is { } text && !string.IsNullOrWhiteSpace(text) ? text.Trim() : null;

    public static int? Integer(JsonElement? element) => element switch
    {
        { ValueKind: JsonValueKind.Number } value when value.TryGetInt32(out var number) && number > 0 => number,
        { ValueKind: JsonValueKind.String } value when int.TryParse(value.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0 => number,
        _ => null,
    };

    public static double? Number(JsonElement? element) => element switch
    {
        { ValueKind: JsonValueKind.Number } value => value.GetDouble(),
        { ValueKind: JsonValueKind.String } value when double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) => number,
        _ => null,
    };
}
