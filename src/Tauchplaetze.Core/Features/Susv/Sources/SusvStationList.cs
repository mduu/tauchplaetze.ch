using System.Text.Json;
using static Tauchplaetze.Core.Features.Susv.Sources.SusvJson;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Susv.Sources;

/// <summary>Ein Eintrag der Karte «Füllstationen» auf susv.ch, so weit wir ihn brauchen. Keine E-Mail-Adressen.</summary>
internal record SusvStation(
    int Id,
    string Title,
    double Latitude,
    double Longitude,
    string DetailUrl,
    string? PostalCode,
    string? Locality,
    string? Website,
    string? Phone,
    string? Description,
    IReadOnlyList<int> Tags);

/// <summary>Die Füllstationen in einer Sprache. <see cref="Skipped"/>: Einträge, die sich nicht lesen liessen.</summary>
internal record SusvStationList(IReadOnlyList<SusvStation> Stations, int Skipped)
{
    /// <remarks>Liest nachsichtig wie <c>SusvMap</c>. Fehlt die Liste ganz, wirft der Parser: Der Call gilt als gescheitert.</remarks>
    public static SusvStationList Parse(string json, Uri baseUri)
    {
        using var document = JsonDocument.Parse(json);
        var list = FindEntries(document.RootElement) ?? throw new FormatException("Keine Liste der Einträge gefunden.");
        var stations = new List<SusvStation>();
        var skipped = 0;
        foreach (var element in list.EnumerateArray())
        {
            if (Read(element, baseUri) is { } station)
            {
                stations.Add(station);
            }
            else
            {
                skipped++;
            }
        }

        return new SusvStationList(stations.DistinctBy(s => s.Id).ToList(), skipped);
    }

    private static SusvStation? Read(JsonElement element, Uri baseUri)
    {
        if (element.ValueKind != JsonValueKind.Object
            || Integer(Property(element, "id")) is not { } id
            || Text(Property(element, "title")) is not { } title
            || Number(Property(element, "lat")) is not { } latitude
            || Number(Property(element, "lng") ?? Property(element, "lon")) is not { } longitude
            || !InSwitzerland(latitude, longitude)
            || SusvLink(Text(Property(element, "detailUrl")), baseUri, FillingStationRules.UrlLength) is not { } detailUrl)
        {
            return null;
        }

        return new SusvStation(
            id,
            SusvRules.Shorten(SusvRules.OneLine(title), FillingStationRules.NameLength),
            FillingStationRules.Coordinate(latitude),
            FillingStationRules.Coordinate(longitude),
            detailUrl,
            Short(Text(Property(element, "zip")), 10),
            Short(Text(Property(element, "location")), 100),
            WebLink(Text(Property(element, "website"))),
            Short(Text(Property(element, "phone")), 30),
            Text(Property(element, "description")) is { } text ? SusvRules.Shorten(SusvRules.OneLine(text), FillingStationRules.TextLength) : null,
            Tags(Property(element, "tagIds")));
    }

    private static string? Short(string? text, int max) => text is null ? null : SusvRules.OneLine(text) is { Length: > 0 } line && line.Length <= max ? line : null;

    /// <summary>Nur absolute Links mit http oder https. Ohne Schema gilt https.</summary>
    private static string? WebLink(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var text = value.Trim();
        if (!text.Contains("://", StringComparison.Ordinal))
        {
            text = "https://" + text;
        }

        return Uri.TryCreate(text, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && uri.Host.Contains('.') && uri.UserInfo.Length == 0
            && uri.ToString() is { Length: <= FillingStationRules.UrlLength } link ? link : null;
    }

    private static IReadOnlyList<int> Tags(JsonElement? element) =>
        element is { ValueKind: JsonValueKind.Array } array ? [.. array.EnumerateArray().Select(e => Integer(e)).OfType<int>().Distinct()] : [];
}
