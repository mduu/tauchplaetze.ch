using System.Text.RegularExpressions;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.Echolot;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Forecasts.Queries;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>Was auf Instagram erscheint (Story 009, «Inhalte», und Story 010, «Termin und Reihenfolge»).</summary>
public static partial class SocialRules
{
    /// <summary>Darunter postet der Job nichts: Ein mittelmässiger Tag ist keine Empfehlung.</summary>
    public const decimal MinIndex = 7.0m;

    public const int WeekendSites = 3;

    /// <summary>Der beste Platz der Rangliste, wenn er gut genug ist. Die Rangliste enthält keine Bergseen.</summary>
    public static RankedSite? StoryPick(BestSites day) =>
        day.Ranking.FirstOrDefault() is { } best && best.DiveIndex >= MinIndex ? best : null;

    public static bool IsWeekendPostDay(DateOnly today) => today.DayOfWeek == DayOfWeek.Friday;

    /// <summary>
    /// Die besten Plätze für das Wochenende, höchstens <see cref="WeekendSites"/>, jeder Platz nur einmal (an seinem besseren Tag).
    /// Nur Plätze ab <see cref="MinIndex"/>. Bei Gleichstand gilt der frühere Tag.
    /// </summary>
    public static IReadOnlyList<WeekendPick> WeekendPicks(IReadOnlyList<BestSites> days) =>
        [.. days
            .SelectMany(day => day.Ranking.Where(s => s.DiveIndex >= MinIndex).Select(site => new WeekendPick(day.Date, site)))
            .OrderByDescending(p => p.Site.DiveIndex)
            .ThenBy(p => p.Date)
            .DistinctBy(p => p.Site.Slug)
            .Take(WeekendSites)];

    /// <summary>Ab dieser Lokalzeit postet der Job nur noch das Echolot, davor Story und Ausblick.</summary>
    public static readonly TimeOnly EveningFrom = new(18, 0);

    /// <summary>Start von Story 010: Plätze mit erster Beschreibung davor erscheinen nicht. Neuigkeiten ab diesem Tag brauchen eine <c>id</c>.</summary>
    public static readonly DateOnly EcholotStart = new(2026, 12, 5);

    /// <summary>Ältere Einträge fallen aus der Warteschlange.</summary>
    public const int EcholotMaxAgeDays = 60;

    private const int TeaserLength = 220;

    /// <summary>Start von Story 013: Nur Einträge des SUSV, die ab diesem Tag zum ersten Mal bestätigt wurden, erscheinen auf Instagram.</summary>
    public static readonly DateOnly SusvStart = new(2026, 12, 12);

    /// <summary>Höchstens so viele Posts des SUSV pro Lauf. Die übrigen folgen im nächsten Lauf.</summary>
    public const int SusvPerRun = 5;

    /// <summary>Höchstlänge des Texts des SUSV im Bildtext. Instagram erlaubt 2200 Zeichen.</summary>
    public const int SusvCaptionTextLength = 1500;

    /// <summary>Höchstlänge des Texts des SUSV im Bild, wie im Banner der Platzseite.</summary>
    public const int SusvImageTextLength = 500;

    /// <summary>Höchstens so viele Plätze nennt das Bild, die übrigen als Zahl.</summary>
    public const int SusvSitesShown = 3;

    /// <summary>Gegenstand des Posts zu einem Eintrag des SUSV.</summary>
    public static string SusvSubject(Guid entryId) => $"susv:{entryId}";

    /// <summary>
    /// Ein Eintrag des SUSV erscheint, wenn ihn auch die Platzseite zeigt: ein Projekt immer, eine Einschränkung, solange ihr Zeitraum nicht vorbei ist.
    /// Bestätigt vor <see cref="SusvStart"/> oder vor mehr als <see cref="EcholotMaxAgeDays"/> Tagen: nie.
    /// </summary>
    public static bool SusvDue(SusvTopic topic, NoticePeriod period, DateTimeOffset firstConfirmedAt, DateOnly today)
    {
        var confirmed = SwissTime.DayOf(firstConfirmedAt);
        return confirmed >= SusvStart && confirmed >= EcholotOldest(today) && (topic != SusvTopic.Restriction || period.Timing(today) is not null);
    }

    public static bool IsEvening(DateTimeOffset now) => SwissTime.TimeOf(now) >= EveningFrom;

    /// <summary>Der älteste Tag, der noch in der Warteschlange steht.</summary>
    public static DateOnly EcholotOldest(DateOnly today) => today.AddDays(-EcholotMaxAgeDays);

    /// <summary>
    /// Der nächste Eintrag der Warteschlange: zuerst neue Funktionen mit <c>id</c>, dann neu beschriebene Plätze und Füllstationen gemeinsam, je die ältesten zuerst.
    /// Ohne Bereits-Gepostetes, ohne Einträge aus der Zukunft und ohne solche älter als <see cref="EcholotMaxAgeDays"/>.
    /// </summary>
    internal static EcholotSubject? EcholotNext(
        IEnumerable<NewsItem> news, IEnumerable<DescribedSiteRef> sites, IEnumerable<StationNews> stations, IReadOnlySet<string> posted, DateOnly today)
    {
        var oldest = EcholotOldest(today);
        bool Fresh(DateOnly day) => day >= oldest && day <= today;
        var features = news
            .Where(n => n is { Id: not null, Instagram: true } && Fresh(n.Date))
            .OrderBy(n => n.Date)
            .Select(n => new EcholotSubject($"news:{n.Id}", News: n));
        var described = sites
            .Where(s => SwissTime.DayOf(s.DescribedAt) >= EcholotStart)
            .Select(s => (At: s.DescribedAt, Subject: new EcholotSubject($"site:{s.Id}", SiteId: s.Id)))
            .Concat(stations.Select(s => (s.At, Subject: new EcholotSubject($"station:{s.Id}", Station: s))))
            .Where(e => Fresh(SwissTime.DayOf(e.At)))
            .OrderBy(e => e.At)
            .Select(e => e.Subject);
        return features.Concat(described).FirstOrDefault(s => !posted.Contains(s.Subject));
    }

    /// <summary>Der erste Satz des ersten Absatzes, ohne Markdown, etwa für den Post eines neu beschriebenen Platzes.</summary>
    public static string? Teaser(string? markdown)
    {
        var paragraph = markdown?.Replace("\r\n", "\n").Split('\n')
            .Select(l => l.Trim())
            .FirstOrDefault(l => l.Length > 0 && !Structure().IsMatch(l));
        if (paragraph is null)
        {
            return null;
        }

        var plain = Emphasis().Replace(Link().Replace(paragraph, "$1"), "");
        var end = SentenceEnd().Match(plain);
        var sentence = end.Success ? plain[..(end.Index + 1)] : plain;
        if (sentence.Length <= TeaserLength)
        {
            return sentence;
        }

        var cut = sentence.LastIndexOf(' ', TeaserLength);
        return sentence[..(cut > 0 ? cut : TeaserLength)] + " …";
    }

    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"^(#{1,3}\s|[-*]\s|\d+\.\s)")]
    private static partial Regex Structure();

    [GeneratedRegex(@"\*\*|\*|(?<!\w)_|_(?!\w)")]
    private static partial Regex Emphasis();

    /// <summary>Satzende vor einem Grossbuchstaben. Ein Punkt nach einem einzelnen Buchstaben, einer Zahl oder einer Abkürzung zählt nicht («z. B.», «am 5. Mai», «St. Gallen»).</summary>
    [GeneratedRegex(@"(?:(?<!\b(?:\p{L}|\d+|ca|bzw|evtl|inkl|max|min|Nr|St|Std|usw|vgl))\.|[!?])(?=\s+\p{Lu})")]
    private static partial Regex SentenceEnd();
}

public record WeekendPick(DateOnly Date, RankedSite Site);

internal record DescribedSiteRef(Guid Id, DateTimeOffset DescribedAt);

/// <summary>Der Gegenstand eines Echolot-Posts: eine neue Funktion, ein neu beschriebener Platz oder eine Füllstation.</summary>
internal record EcholotSubject(string Subject, NewsItem? News = null, Guid? SiteId = null, StationNews? Station = null);
