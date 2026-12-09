using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Analytics;
using Tauchplaetze.Core.Features.Analytics.Queries;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Analytics;

/// <remarks>`cms.md`, «Analyse».</remarks>
public class GetUsageReportTests(SqlServer sql) : SqlTest(sql)
{
    private static readonly DateOnly Today = new(2026, 10, 17);

    [SqlFact]
    public async Task Die_Auswertung_nimmt_nur_die_Tage_des_Zeitraums_und_nennt_nur_veroeffentlichte_Plaetze_mit_Namen()
    {
        // Arrange
        var admin = await Admin();
        await Sql.Arrange(Seed);

        // Act
        var report = (await Query<GetUsageReportQuery, UsageReport?>(new GetUsageReportQuery(admin, 7)))!;

        // Assert
        Assert.Equal([Today.AddDays(-6), Today], [report.Days[0], report.Days[^1]]);
        Assert.Equal((7, 30, 10, 4), (report.Totals.Visitors, report.Totals.PageViews, report.Totals.BotHits, report.Totals.BotNotFound));
        Assert.Equal(0.25, report.Totals.BotShare);
        Assert.Equal(0.75, report.Totals.MobileShare);
        Assert.Equal([0, 0, 0, 0, 0, 3, 4], report.VisitorsPerDay);
        Assert.Equal([0, 0, 0, 0, 0, 5, 9], report.BotsPerDay);
        var site = Assert.Single(report.TopSites);
        Assert.Equal(("Riff Williams", 9), (site.Name, site.Views));
        Assert.Equal([0, 0, 0, 0, 0, 4, 5], site.ViewsPerDay);
        Assert.Equal([new UsageCount("de", 11), new UsageCount("fr", 2)], report.Languages);
        Assert.Equal([new UsageCount(nameof(PageKind.Start), 2)], report.Pages);
    }

    [SqlFact]
    public async Task Ohne_Admin_gibt_es_keine_Auswertung()
    {
        // Act
        var report = await Query<GetUsageReportQuery, UsageReport?>(new GetUsageReportQuery("unbekannt", 30));

        // Assert
        Assert.Null(report);
    }

    private static Task Seed(TauchplaetzeDbContext db)
    {
        var lake = new WaterBody { Slug = "zuerichsee", NameDe = "Zürichsee", WaterBodyType = WaterBodyType.Lake, Centroid = GeoPoints.Create(47.26, 8.68), IsActive = true };
        db.DiveSites.AddRange(Site(lake, "riff-williams", "Riff Williams", DiveSiteStatus.Published), Site(lake, "entwurf", "Entwurf", DiveSiteStatus.Draft));
        var yesterday = Today.AddDays(-1);
        var tooOld = Today.AddDays(-7);
        db.UsageDays.AddRange(
            new UsageDay { Date = tooOld, Visitors = 100, PageViews = 100, BotHits = 100, BotNotFound = 100 },
            new UsageDay { Date = yesterday, Visitors = 3, PageViews = 14, BotHits = 4, BotNotFound = 1 },
            new UsageDay { Date = Today, Visitors = 4, PageViews = 16, BotHits = 6, BotNotFound = 3 });
        db.UsagePages.AddRange(
            new UsagePage { Date = tooOld, Kind = PageKind.DiveSite, Key = "entwurf", Language = "de", Views = 50 },
            new UsagePage { Date = yesterday, Kind = PageKind.DiveSite, Key = "riff-williams", Language = "de", Views = 4 },
            new UsagePage { Date = Today, Kind = PageKind.DiveSite, Key = "riff-williams", Language = "de", Views = 3 },
            new UsagePage { Date = Today, Kind = PageKind.DiveSite, Key = "riff-williams", Language = "fr", Views = 2 },
            new UsagePage { Date = Today, Kind = PageKind.DiveSite, Key = "entwurf", Language = "de", Views = 2 },
            new UsagePage { Date = Today, Kind = PageKind.Start, Key = "", Language = "de", Views = 2 });
        db.UsageDevices.AddRange(
            new UsageDevice { Date = Today, Device = DeviceClass.Mobile, Visitors = 3 },
            new UsageDevice { Date = Today, Device = DeviceClass.Desktop, Visitors = 1 });
        return Task.CompletedTask;
    }

    private static DiveSite Site(WaterBody waterBody, string slug, string name, DiveSiteStatus status) => new()
    {
        Id = Guid.CreateVersion7(),
        Slug = slug,
        Name = name,
        WaterBody = waterBody,
        Location = GeoPoints.Create(47.3, 8.6),
        Status = status,
    };

    private async Task<string> Admin() =>
        (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
}
