using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.DiveSites;

namespace Tauchplaetze.Core.Features.Analytics.Queries;

/// <summary>Die Analyse der letzten <paramref name="Days"/> Tage bis heute (Schweizer Zeit, `cms.md`, «Analyse»). Nur Admins, sonst <c>null</c>.</summary>
public record GetUsageReportQuery(string AdminId, int Days);

internal class GetUsageReportHandler(TauchplaetzeDbContext dbContext, AccountRoles roles, TimeProvider time) : IQueryHandler<GetUsageReportQuery, UsageReport?>
{
    private const int TopSites = 10;

    private const int TopNotFound = 30;

    private const int MaxDays = 366;

    public async Task<UsageReport?> Handle(GetUsageReportQuery query, CancellationToken ct = default)
    {
        if (!(await roles.Of(query.AdminId)).CanAdminister)
        {
            return null;
        }

        var to = SwissTime.Today(time);
        var days = Enumerable.Range(0, Math.Clamp(query.Days, 1, MaxDays)).Select(i => to.AddDays(-i)).Reverse().ToList();
        var from = days[0];

        var usageDays = await dbContext.UsageDays.AsNoTracking().Where(d => d.Date >= from && d.Date <= to).ToDictionaryAsync(d => d.Date, ct);
        var pages = await dbContext.UsagePages.AsNoTracking().Where(p => p.Date >= from && p.Date <= to)
            .Select(p => new { p.Date, p.Kind, p.Key, p.Language, p.Views }).ToListAsync(ct);
        var sources = await Counts(dbContext.UsageSources.Where(s => s.Date >= from && s.Date <= to).GroupBy(s => s.Source)
            .Select(g => new UsageCount(g.Key, g.Sum(s => s.Visitors))), ct);
        var devices = (await dbContext.UsageDevices.AsNoTracking().Where(d => d.Date >= from && d.Date <= to)
                .GroupBy(d => d.Device).Select(g => new { g.Key, Count = g.Sum(d => d.Visitors) }).ToListAsync(ct))
            .Select(d => new UsageCount(d.Key.ToString(), d.Count)).OrderByDescending(d => d.Count).ToList();
        var bots = await Counts(dbContext.UsageBots.Where(b => b.Date >= from && b.Date <= to).GroupBy(b => b.Bot)
            .Select(g => new UsageCount(g.Key, g.Sum(b => b.Hits))), ct);
        var notFound = (await dbContext.UsageNotFound.AsNoTracking().Where(n => n.Date >= from && n.Date <= to).GroupBy(n => n.Path)
                .Select(g => new { Path = g.Key, Hits = g.Sum(n => n.Hits) }).OrderByDescending(c => c.Hits).ThenBy(c => c.Path).Take(TopNotFound).ToListAsync(ct))
            .Select(c => new UsageCount(c.Path, c.Hits)).ToList();

        var siteViews = pages.Where(p => p.Kind == PageKind.DiveSite).GroupBy(p => p.Key)
            .Select(g => new { Slug = g.Key, Views = g.Sum(p => p.Views), PerDay = g.GroupBy(p => p.Date).ToDictionary(d => d.Key, d => d.Sum(p => p.Views)) })
            .OrderByDescending(s => s.Views).ThenBy(s => s.Slug).ToList();
        var slugs = siteViews.Select(s => s.Slug).ToList();
        var names = await dbContext.DiveSites.AsNoTracking().Where(s => s.Status == DiveSiteStatus.Published && slugs.Contains(s.Slug))
            .ToDictionaryAsync(s => s.Slug, s => s.Name, ct);
        var topSites = siteViews.Where(s => names.ContainsKey(s.Slug)).Take(TopSites)
            .Select(s => new UsageSite(s.Slug, names[s.Slug], s.Views, days.Select(d => s.PerDay.GetValueOrDefault(d)).ToList())).ToList();

        var totals = Totals(usageDays.Values.ToList(), devices);
        return new UsageReport(
            days,
            totals,
            days.Select(d => usageDays.GetValueOrDefault(d)?.Visitors ?? 0).ToList(),
            days.Select(d => usageDays.GetValueOrDefault(d)?.PageViews ?? 0).ToList(),
            sources,
            devices,
            topSites,
            Ranked(pages.Where(p => p.Kind != PageKind.DiveSite).GroupBy(p => p.Kind.ToString()).Select(g => new UsageCount(g.Key, g.Sum(p => p.Views)))),
            Ranked(pages.GroupBy(p => p.Language).Select(g => new UsageCount(g.Key, g.Sum(p => p.Views)))),
            bots,
            notFound);
    }

    private static UsageTotals Totals(IReadOnlyList<UsageDay> days, IReadOnlyList<UsageCount> devices)
    {
        var visitors = days.Sum(d => d.Visitors);
        var pageViews = days.Sum(d => d.PageViews);
        var botHits = days.Sum(d => d.BotHits);
        var deviceVisitors = devices.Sum(d => d.Count);
        var mobile = devices.Where(d => d.Name == nameof(DeviceClass.Mobile)).Sum(d => d.Count);
        return new UsageTotals(
            visitors,
            pageViews,
            botHits,
            days.Sum(d => d.BotNotFound),
            deviceVisitors > 0 ? (double)mobile / deviceVisitors : null,
            pageViews + botHits > 0 ? (double)botHits / (pageViews + botHits) : null);
    }

    private static async Task<IReadOnlyList<UsageCount>> Counts(IQueryable<UsageCount> counts, CancellationToken ct) =>
        Ranked(await counts.AsNoTracking().ToListAsync(ct));

    private static IReadOnlyList<UsageCount> Ranked(IEnumerable<UsageCount> counts) => counts.OrderByDescending(c => c.Count).ThenBy(c => c.Name).ToList();
}
