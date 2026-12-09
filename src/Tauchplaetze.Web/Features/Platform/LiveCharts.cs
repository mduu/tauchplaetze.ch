using System.Globalization;
using Microsoft.Extensions.Localization;
using Tauchplaetze.Core.Features.Analytics;
using Tauchplaetze.Web.Localization;

namespace Tauchplaetze.Web.Features.Platform;

/// <summary>Achsen, Marker und Linien der Live-Ansicht (Story 012), für die Analyse und die Übersicht.</summary>
internal sealed record LiveCharts(
    IReadOnlyList<string> MinuteLabels,
    IReadOnlyList<string> HourLabels,
    IReadOnlyList<TimeChart.Marker> MinuteMarkers,
    IReadOnlyList<TimeChart.Marker> HourMarkers)
{
    public static LiveCharts Of(LiveUsage live, IStringLocalizer<AdminStrings> l) => new(
        [.. live.Minutes.Select(m => m.ToString("HH:mm", CultureInfo.InvariantCulture))],
        [.. live.Hours.Select(h => h.ToString("HH", CultureInfo.InvariantCulture))],
        Markers(live, live.Minutes[0], TimeSpan.FromMinutes(1), l),
        Markers(live, live.Hours[0], TimeSpan.FromHours(1), l));

    public static IReadOnlyList<TimeChart.Line> Traffic(IReadOnlyList<LiveCounts> counts, IStringLocalizer<AdminStrings> l) =>
    [
        new(l["Analytics_PageViews"], [.. counts.Select(c => (double)c.PageViews)], "var(--mud-palette-secondary)"),
        new(l["Analytics_Visitors"], [.. counts.Select(c => (double)c.Visitors)], "var(--mud-palette-primary)"),
    ];

    public static IReadOnlyList<TimeChart.Line> HumansAndBots(IEnumerable<int> humans, IEnumerable<int> bots, IStringLocalizer<AdminStrings> l) =>
    [
        new(l["Analytics_Humans"], [.. humans.Select(h => (double)h)], "var(--mud-palette-primary)"),
        new(l["Analytics_BotsLine"], [.. bots.Select(b => (double)b)], "var(--mud-palette-text-secondary)"),
    ];

    public static IReadOnlyList<TimeChart.Line> HumansAndBots(IReadOnlyList<LiveCounts> counts, IStringLocalizer<AdminStrings> l) =>
        HumansAndBots(counts.Select(c => c.PageViews), counts.Select(c => c.BotHits + c.BotNotFound), l);

    /// <summary>Ein Marker steht auf dem Punkt der Minute oder Stunde, in der die App startete.</summary>
    private static List<TimeChart.Marker> Markers(LiveUsage live, DateTime first, TimeSpan step, IStringLocalizer<AdminStrings> l) =>
        [.. live.Starts
            .Where(s => s.At >= first)
            .Select(s => new TimeChart.Marker(
                Math.Floor((s.At - first) / step),
                $"{s.At:HH:mm} {(s.IsDeployment ? l["Analytics_Marker_Deploy", ShortCommit(s.Commit)] : l["Analytics_Marker_Restart"])}",
                s.IsDeployment))];

    private static string ShortCommit(string? commit) => commit is null ? "" : commit[..Math.Min(7, commit.Length)];
}
