using System.Globalization;
using Tauchplaetze.Core.Features.DiveSites.Queries;

namespace Tauchplaetze.Web.Features.DiveSites;

/// <summary>Sortierung und Seite einer Platzliste aus der URL (`sort`, `page`). Ungültige Werte gelten als nicht gesetzt.</summary>
internal static class FinderUrl
{
    public static SiteSort? Sort(string? key) => key switch
    {
        "index" => SiteSort.Index,
        "name" => SiteSort.Name,
        "distance" => SiteSort.Distance,
        _ => null,
    };

    public static int Page(string? text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var page) && page > 0 ? page : 1;

    /// <summary>Die Adresse mit den Parametern, ohne leere.</summary>
    public static string Of(string path, IEnumerable<KeyValuePair<string, string>> query)
    {
        var parts = query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}").ToList();
        return parts.Count == 0 ? path : $"{path}?{string.Join("&", parts)}";
    }
}
