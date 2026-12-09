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
        var pages = dbContext.UsagePages.AsNoTracking().Where(p => p.Date >= from && p.Date <= to);
        var pageKinds = await pages.Where(p => p.Kind != PageKind.DiveSite).GroupBy(p => p.Kind)
            .Select(g => new { Kind = g.Key, Views = g.Sum(p => p.Views) }).ToListAsync(ct);
        var languages = await Counts(pages.GroupBy(p => p.Language).Select(g => new UsageCount(g.Key, g.Sum(p => p.Views))), ct);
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

        var topSites = await TopSiteViews(pages.Where(p => p.Kind == PageKind.DiveSite), days, ct);

        var totals = Totals(usageDays.Values.ToList(), devices);
        return new UsageReport(
            days,
            totals,
            days.Select(d => usageDays.GetValueOrDefault(d)?.Visitors ?? 0).ToList(),
            days.Select(d => usageDays.GetValueOrDefault(d)?.PageViews ?? 0).ToList(),
            sources,
            devices,
            topSites,
            Ranked(pageKinds.Select(p => new UsageCount(p.Kind.ToString(), p.Views))),
            languages,
            bots,
            notFound);
    }

    /// <remarks>Summiert alle Plätze in SQL. Die Werte pro Tag lädt nur die zweite Abfrage, für die Top-Plätze.</remarks>
    private async Task<IReadOnlyList<UsageSite>> TopSiteViews(IQueryable<UsagePage> sitePages, IReadOnlyList<DateOnly> days, CancellationToken ct)
    {
        var siteViews = (await sitePages.GroupBy(p => p.Key).Select(g => new { Slug = g.Key, Views = g.Sum(p => p.Views) }).ToListAsync(ct))
            .OrderByDescending(s => s.Views).ThenBy(s => s.Slug).ToList();
        var slugs = siteViews.Select(s => s.Slug).ToList();
        var names = await dbContext.DiveSites.AsNoTracking().Where(s => s.Status == DiveSiteStatus.Published && slugs.Contains(s.Slug))
            .ToDictionaryAsync(s => s.Slug, s => s.Name, ct);
        var top = siteViews.Where(s => names.ContainsKey(s.Slug)).Take(TopSites).ToList();
        var topSlugs = top.Select(s => s.Slug).ToList();
        var perDay = (await sitePages.Where(p => topSlugs.Contains(p.Key)).GroupBy(p => new { p.Key, p.Date })
                .Select(g => new { g.Key.Key, g.Key.Date, Views = g.Sum(p => p.Views) }).ToListAsync(ct))
            .ToDictionary(v => (v.Key, v.Date), v => v.Views);
        return top.Select(s => new UsageSite(s.Slug, names[s.Slug], s.Views, days.Select(d => perDay.GetValueOrDefault((s.Slug, d))).ToList())).ToList();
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
