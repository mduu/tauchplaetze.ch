using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Forecasts.Calculation;

namespace Tauchplaetze.Core.Features.Forecasts.Queries;

/// <summary>Der Median des Index aller öffentlichen Plätze eines Gewässers für heute und die folgenden Tage mit Index, dazu die Tendenz (Story 014).</summary>
public record GetWaterBodyOutlookQuery(int WaterBodyId);

/// <summary>Die Tage mit Index, ab heute aufsteigend. <see cref="Trend"/> fehlt mit weniger als zwei Tagen.</summary>
public record WaterBodyOutlook(IReadOnlyList<OutlookDay> Days, OutlookTrend? Trend);

/// <summary>Ein Tag mit dem Median des Index, der Zahl der Plätze mit Index und dem häufigsten wichtigsten Grund der Plätze (<see cref="ReasonCode"/>).</summary>
public record OutlookDay(DateOnly Date, decimal MedianIndex, int Sites, ReasonCode? Reason = null);

/// <summary>Richtung des Index bis zum letzten Tag mit Index.</summary>
public enum OutlookTrend
{
    Better,

    Same,

    Worse,
}

internal class GetWaterBodyOutlookHandler(TauchplaetzeDbContext dbContext, TimeProvider time) : IQueryHandler<GetWaterBodyOutlookQuery, WaterBodyOutlook>
{
    public async Task<WaterBodyOutlook> Handle(GetWaterBodyOutlookQuery query, CancellationToken ct = default)
    {
        var today = SwissTime.Today(time);
        var last = today.AddDays(OutlookRules.Days - 1);
        var forecasts = await dbContext.DailyForecasts
            .AsNoTracking()
            .Where(f => f.Date >= today && f.Date <= last && f.DiveIndex != null)
            .Join(dbContext.DiveSites.Where(s => s.Status == DiveSiteStatus.Published && s.WaterBodyId == query.WaterBodyId), f => f.DiveSiteId, s => s.Id,
                (f, s) => new { f.Date, Index = f.DiveIndex!.Value, f.ReasonCodes })
            .ToListAsync(ct);

        var days = forecasts
            .GroupBy(f => f.Date)
            .OrderBy(g => g.Key)
            .Select(g => new OutlookDay(g.Key, History.Median([.. g.Select(f => f.Index)]), g.Count(), OutlookRules.Reason([.. g.Select(f => ReasonCodes.Parse(f.ReasonCodes))])))
            .ToList();
        return new WaterBodyOutlook(days, OutlookRules.Trend(days));
    }
}
