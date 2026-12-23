using System.Text.Json;
using System.Text.RegularExpressions;

namespace Tauchplaetze.Web.Tests;

internal static class JsonLd
{
    public static List<JsonElement> GraphOf(string html)
    {
        var json = Regex.Match(html, "<script type=\"application/ld\\+json\">(.*?)</script>", RegexOptions.Singleline).Groups[1].Value;
        using var document = JsonDocument.Parse(json);
        Assert.Equal("https://schema.org", document.RootElement.GetProperty("@context").GetString());
        return [.. document.RootElement.GetProperty("@graph").EnumerateArray().Select(e => e.Clone())];
    }
}
