using System.Globalization;
using System.Text.Json;
using static Tauchplaetze.Core.Features.Susv.Sources.SusvJson;

namespace Tauchplaetze.Core.Features.Susv.Sources;

/// <summary>Ein Eintrag einer Karte auf susv.ch, so weit wir ihn brauchen.</summary>
internal record SusvMapEntry(int Id, string Title, string? Teaser, DateTimeOffset? PublishedAt, double Latitude, double Longitude, string DetailUrl);

/// <summary>Die Einträge eines Themas in einer Sprache. <see cref="Skipped"/>: Einträge, die sich nicht lesen liessen.</summary>
internal record SusvMap(IReadOnlyList<SusvMapEntry> Entries, int Skipped)
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

    private static readonly string[] DateFormats = ["yyyy-MM-dd HH:mm:ss.ffffff", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd"];

    /// <remarks>
    /// Liest nachsichtig (`stories/002-susv-import-und-moderation.md`, «Robust gegen Umbauten der Seite»). Ein unlesbarer Eintrag fällt weg.
    /// Fehlt die Liste ganz, wirft der Parser: Der Call gilt als gescheitert, und nichts wird entfernt.
    /// </remarks>
    public static SusvMap Parse(string json, Uri baseUri)
    {
        using var document = JsonDocument.Parse(json);
        var list = SusvJson.FindEntries(document.RootElement) ?? throw new FormatException("Keine Liste der Einträge gefunden.");
        var entries = new List<SusvMapEntry>();
        var skipped = 0;
        foreach (var element in list.EnumerateArray())
        {
            if (Read(element, baseUri) is { } entry)
            {
                entries.Add(entry);
            }
            else
            {
                skipped++;
            }
        }

        return new SusvMap(entries.DistinctBy(e => e.Id).ToList(), skipped);
    }

    private static SusvMapEntry? Read(JsonElement element, Uri baseUri)
    {
        if (element.ValueKind != JsonValueKind.Object
            || Integer(Property(element, "id")) is not { } id
            || Text(Property(element, "title")) is not { } title
            || Number(Property(element, "lat")) is not { } latitude
            || Number(Property(element, "lng") ?? Property(element, "lon")) is not { } longitude
            || !InSwitzerland(latitude, longitude))
        {
            return null;
        }

        var url = SusvLink(Text(Property(element, "detailUrl")), baseUri, SusvRules.UrlLength);
        if (url is null)
        {
            return null;
        }

        return new SusvMapEntry(
            id,
            SusvRules.Shorten(SusvRules.OneLine(title), SusvRules.TitleLength),
            Text(Property(element, "teaserText")) is { } teaser ? SusvRules.Shorten(SusvRules.OneLine(teaser), SusvRules.TeaserLength) : null,
            Date(Property(element, "date")),
            Math.Round(latitude, 6),
            Math.Round(longitude, 6),
            url);
    }

    private static DateTimeOffset? Date(JsonElement? element)
    {
        var text = element switch
        {
            { ValueKind: JsonValueKind.Object } value => Text(Property(value, "date")),
            { ValueKind: JsonValueKind.String } value => value.GetString(),
            _ => null,
        };
        if (text is null)
        {
            return null;
        }

        if (DateTime.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return new DateTimeOffset(local, Zone.GetUtcOffset(local));
        }

        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed) ? parsed : null;
    }
}
