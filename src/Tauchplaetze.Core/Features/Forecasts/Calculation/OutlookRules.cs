using Tauchplaetze.Core.Features.Forecasts.Queries;

namespace Tauchplaetze.Core.Features.Forecasts.Calculation;

/// <summary>Regeln des Ausblicks pro Gewässer (Story 014).</summary>
internal static class OutlookRules
{
    /// <summary>Tage ab heute, wie die Prognose (`forecast.md`).</summary>
    public const int Days = 5;

    /// <summary>Ab dieser Änderung des Medians gilt es als besser oder schlechter.</summary>
    public const decimal Threshold = 0.5m;

    /// <summary>Der Ausblick eines Gewässers aus den Prognosen seiner Plätze: pro Tag Median und Grund, dazu die Tendenz. Ohne Gründe fehlt <see cref="OutlookDay.Reason"/>.</summary>
    public static WaterBodyOutlook Outlook(IEnumerable<(DateOnly Date, decimal Index, IReadOnlyList<ReasonCode> Reasons)> forecasts)
    {
        var days = forecasts
            .GroupBy(f => f.Date)
            .OrderBy(g => g.Key)
            .Select(g => new OutlookDay(g.Key, History.Median([.. g.Select(f => f.Index)]), g.Count(), Reason([.. g.Select(f => f.Reasons)])))
            .ToList();
        return new WaterBodyOutlook(days, Trend(days));
    }

    /// <summary>Vergleicht heute mit dem letzten Tag mit Index. Mit weniger als zwei Tagen: keine Tendenz.</summary>
    public static OutlookTrend? Trend(IReadOnlyList<OutlookDay> days)
    {
        if (days.Count < 2)
        {
            return null;
        }

        var change = days[^1].MedianIndex - days[0].MedianIndex;
        return change >= Threshold ? OutlookTrend.Better
            : change <= -Threshold ? OutlookTrend.Worse
            : OutlookTrend.Same;
    }

    /// <summary>Der wichtigste Grund, den die meisten Plätze an diesem Tag haben (je der erste Grund). Bei Gleichstand der frühere in <see cref="ReasonCode"/>.</summary>
    public static ReasonCode? Reason(IReadOnlyList<IReadOnlyList<ReasonCode>> reasonsPerSite) =>
        reasonsPerSite
            .Where(r => r.Count > 0)
            .GroupBy(r => r[0])
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => (ReasonCode?)g.Key)
            .FirstOrDefault();
}
