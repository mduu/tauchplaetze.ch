using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Forecasts.Calculation;

namespace Tauchplaetze.Core.Features.Forecasts.Queries;

/// <summary>
/// Der Ausblick aller Gewässer mit Index heute, pro Gewässer-ID, ohne Gründe. Der erste Tag ist immer heute.
/// Regeln wie <see cref="GetWaterBodyOutlookQuery"/>.
/// </summary>
public record GetWaterBodyOutlooksQuery;

internal class GetWaterBodyOutlooksHandler(TauchplaetzeDbContext dbContext, TimeProvider time)
    : IQueryHandler<GetWaterBodyOutlooksQuery, IReadOnlyDictionary<int, WaterBodyOutlook>>
{
    private static readonly IReadOnlyList<ReasonCode> NoReasons = [];

    public async Task<IReadOnlyDictionary<int, WaterBodyOutlook>> Handle(GetWaterBodyOutlooksQuery query, CancellationToken ct = default)
    {
        var today = SwissTime.Today(time);
        var last = today.AddDays(OutlookRules.Days - 1);
        var forecasts = await dbContext.DailyForecasts
            .AsNoTracking()
            .Where(f => f.Date >= today && f.Date <= last && f.DiveIndex != null)
            .Join(dbContext.DiveSites.Where(s => s.Status == DiveSiteStatus.Published), f => f.DiveSiteId, s => s.Id,
                (f, s) => new { s.WaterBodyId, f.Date, Index = f.DiveIndex!.Value })
            .ToListAsync(ct);

        return forecasts
            .GroupBy(f => f.WaterBodyId)
            .Where(water => water.Any(f => f.Date == today))
            .ToDictionary(water => water.Key, water => OutlookRules.Outlook(water.Select(f => (f.Date, f.Index, NoReasons))));
    }
}
