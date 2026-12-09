using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Analytics;
using Tauchplaetze.Core.Features.Analytics.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Analytics;

/// <remarks>Story 012. Jetzt ist 10:00 UTC, in der Schweiz 12:00 (Sommerzeit).</remarks>
public class GetLiveUsageTests(SqlServer sql) : SqlTest(sql)
{
    private static readonly DateTime Now = new(2026, 10, 17, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateOnly Today = new(2026, 10, 17);

    [SqlFact]
    public async Task Live_zeigt_60_Minuten_und_24_Stunden_mit_Fehlerquote_Herkunft_und_Deploys()
    {
        // Arrange
        var admin = await Admin();
        await Sql.Arrange(db =>
        {
            db.UsageMinutes.AddRange(
                new UsageMinute { Minute = Now, PageViews = 2, Requests = 10, Errors = 1 },
                new UsageMinute { Minute = Now.AddMinutes(-2), PageViews = 1, Requests = 10 },
                new UsageMinute { Minute = Now.AddMinutes(-60), Requests = 5, Errors = 5 });
            db.UsageHours.Add(new UsageHour { Date = Today, Hour = 11, Visitors = 4, PageViews = 9 });
            db.UsageHourSources.AddRange(
                new UsageHourSource { Date = Today, Hour = 11, Source = "instagram", Visitors = 3 },
                new UsageHourSource { Date = Today.AddDays(-1), Hour = 5, Source = "google", Visitors = 9 });
            db.AppStarts.AddRange(
                new AppStart { StartedAt = new DateTimeOffset(Now.AddDays(-2)), Commit = "aaa" },
                new AppStart { StartedAt = new DateTimeOffset(Now.AddHours(-2)), Commit = "bbb" },
                new AppStart { StartedAt = new DateTimeOffset(Now.AddMinutes(-30)), Commit = "bbb" });
            return Task.CompletedTask;
        });

        // Act
        var live = (await Query<GetLiveUsageQuery, LiveUsage?>(new GetLiveUsageQuery(admin)))!;

        // Assert
        Assert.Equal((60, new DateTime(2026, 10, 17, 11, 1, 0), new DateTime(2026, 10, 17, 12, 0, 0)), (live.Minutes.Count, live.Minutes[0], live.Minutes[^1]));
        Assert.Equal([1, 0, 2], live.PerMinute.TakeLast(3).Select(m => m.PageViews));
        Assert.Equal((3, 20, 1), (live.LastFiveMinutes.PageViews, live.LastFiveMinutes.Requests, live.LastFiveMinutes.Errors));
        Assert.Equal((24, new DateTime(2026, 10, 16, 13, 0, 0)), (live.Hours.Count, live.Hours[0]));
        var eleven = live.PerHour[live.Hours.ToList().IndexOf(new DateTime(2026, 10, 17, 11, 0, 0))];
        Assert.Equal((4, 9, 15, 5), (eleven.Visitors, eleven.PageViews, eleven.Requests, eleven.Errors));
        var source = Assert.Single(live.SourcesPerHour);
        Assert.Equal(("instagram", 3), (source.Name, source.Total));
        Assert.Equal([(new DateTime(2026, 10, 17, 10, 0, 0), true), (new DateTime(2026, 10, 17, 11, 30, 0), false)], live.Starts.Select(s => (s.At, s.IsDeployment)));
    }

    [SqlFact]
    public async Task Ohne_Admin_gibt_es_keine_Live_Ansicht()
    {
        // Act
        var live = await Query<GetLiveUsageQuery, LiveUsage?>(new GetLiveUsageQuery("unbekannt"));

        // Assert
        Assert.Null(live);
    }

    private async Task<string> Admin() =>
        (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
}
