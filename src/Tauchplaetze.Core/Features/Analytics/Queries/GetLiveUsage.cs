using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Analytics.Queries;

/// <summary>Die Live-Ansicht der Analyse (Story 012, `cms.md`, «Analyse»). Nur Admins, sonst <c>null</c>.</summary>
public record GetLiveUsageQuery(string AdminId);

internal class GetLiveUsageHandler(TauchplaetzeDbContext dbContext, AccountRoles roles, TimeProvider time) : IQueryHandler<GetLiveUsageQuery, LiveUsage?>
{
    private const int LiveMinutes = 60;

    private const int RecentMinutes = 5;

    private const int DayHours = 24;

    private const int TopSources = 6;

    public async Task<LiveUsage?> Handle(GetLiveUsageQuery query, CancellationToken ct = default)
    {
        if (!(await roles.Of(query.AdminId)).CanAdminister)
        {
            return null;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var thisMinute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc);
        var thisHour = thisMinute.AddMinutes(-thisMinute.Minute);
        var minutes = Enumerable.Range(0, LiveMinutes).Select(i => thisMinute.AddMinutes(i - LiveMinutes + 1)).ToList();
        var hours = Enumerable.Range(0, DayHours).Select(i => thisHour.AddHours(i - DayHours + 1)).ToList();

        var stored = await dbContext.UsageMinutes.AsNoTracking().Where(m => m.Minute >= hours[0]).ToListAsync(ct);
        var perMinute = stored.ToDictionary(m => m.Minute, Counts);
        var liveMinutes = minutes.Select(m => perMinute.GetValueOrDefault(m, LiveCounts.None)).ToList();

        var localHours = hours.Select(h => SwissTime.Local(new DateTimeOffset(h))).ToList();
        var firstDay = DateOnly.FromDateTime(localHours[0]);
        var hourRows = await dbContext.UsageHours.AsNoTracking().Where(h => h.Date >= firstDay).ToListAsync(ct);
        var visitsPerHour = hourRows.ToDictionary(h => (h.Date, (int)h.Hour));
        var perHour = hours.Select((utcHour, i) =>
        {
            var fromMinutes = stored.Where(m => m.Minute >= utcHour && m.Minute < utcHour.AddHours(1)).Select(Counts).Aggregate(LiveCounts.None, (sum, c) => sum.Add(c));
            var visits = visitsPerHour.GetValueOrDefault(Key(localHours[i]));
            return fromMinutes with { Visitors = visits?.Visitors ?? 0, PageViews = visits?.PageViews ?? 0 };
        }).ToList();

        var sourceRows = await dbContext.UsageHourSources.AsNoTracking().Where(s => s.Date >= firstDay).ToListAsync(ct);
        var sources = sourceRows
            .GroupBy(s => s.Source)
            .Select(g =>
            {
                var values = g.ToDictionary(s => (s.Date, (int)s.Hour), s => s.Visitors);
                var series = localHours.Select(h => values.GetValueOrDefault(Key(h))).ToList();
                return new UsageSeries(g.Key, series.Sum(), series);
            })
            .Where(s => s.Total > 0)
            .OrderByDescending(s => s.Total).ThenBy(s => s.Name)
            .Take(TopSources)
            .ToList();

        return new LiveUsage(
            minutes.Select(m => SwissTime.Local(new DateTimeOffset(m))).ToList(),
            liveMinutes,
            liveMinutes.TakeLast(RecentMinutes).Aggregate(LiveCounts.None, (sum, c) => sum.Add(c)),
            localHours,
            perHour,
            sources,
            await Starts(new DateTimeOffset(hours[0]), ct));
    }

    private async Task<IReadOnlyList<AppStartMarker>> Starts(DateTimeOffset from, CancellationToken ct)
    {
        var before = await dbContext.AppStarts.AsNoTracking().Where(s => s.StartedAt < from).OrderByDescending(s => s.StartedAt).Select(s => s.Commit).FirstOrDefaultAsync(ct);
        var starts = await dbContext.AppStarts.AsNoTracking().Where(s => s.StartedAt >= from).OrderBy(s => s.StartedAt).ToListAsync(ct);
        var previous = before;
        var markers = new List<AppStartMarker>();
        foreach (var start in starts)
        {
            markers.Add(new AppStartMarker(SwissTime.Local(start.StartedAt), start.Commit, start.Commit != previous));
            previous = start.Commit;
        }

        return markers;
    }

    private static (DateOnly, int) Key(DateTime local) => (DateOnly.FromDateTime(local), local.Hour);

    private static LiveCounts Counts(UsageMinute m) => new(m.PageViews, m.Visitors, m.BotHits, m.BotNotFound, m.NotFound, m.Requests, m.Errors);
}
