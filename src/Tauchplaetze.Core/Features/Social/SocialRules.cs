using Tauchplaetze.Core.Features.Forecasts.Queries;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>Welche Plätze auf Instagram erscheinen (Story 009, «Inhalte»).</summary>
public static class SocialRules
{
    /// <summary>Darunter postet der Job nichts: Ein mittelmässiger Tag ist keine Empfehlung.</summary>
    public const decimal MinIndex = 7.0m;

    public const int WeekendSites = 3;

    /// <summary>Der beste Platz des Tages, wenn er gut genug ist. Bergseen zählen nicht, sie sind ein Ausflug.</summary>
    public static RankedSite? StoryPick(BestSites day) =>
        day.Ranking.FirstOrDefault() is { } best && best.DiveIndex >= MinIndex ? best : null;

    /// <summary>Am Freitag gibt es den Ausblick auf Samstag und Sonntag.</summary>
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
}

/// <summary>Ein Platz im Ausblick mit seinem Tag.</summary>
public record WeekendPick(DateOnly Date, RankedSite Site);
