using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Analytics;
using Tauchplaetze.Core.Features.Analytics.Commands;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Analytics;

/// <remarks>Story 011, «Speicher».</remarks>
public class FlushUsageTests(SqlServer sql) : SqlTest(sql)
{
    private const string Chrome = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    [SqlFact]
    public async Task Der_Flush_addiert_zu_den_Summen_des_Tages_und_legt_neue_Rows_an()
    {
        // Arrange
        var today = new DateOnly(2026, 10, 17);
        await Sql.Arrange(db =>
        {
            db.UsageDays.Add(new UsageDay { Date = today, Visitors = 10, PageViews = 30, BotHits = 5, BotNotFound = 7 });
            db.UsagePages.Add(new UsagePage { Date = today, Kind = PageKind.DiveSite, Key = "riff-williams", Language = "de", Views = 4 });
            db.UsageSources.Add(new UsageSource { Date = today, Source = "google", Visitors = 3 });
            db.UsageBots.Add(new UsageBot { Date = today, Bot = "Googlebot", Hits = 5 });
            return Task.CompletedTask;
        });
        await Record("/de/tauchplaetze/riff-williams", Chrome, "203.0.113.10", "https://www.google.ch/");
        await Record("/de/tauchplaetze/riff-williams", Chrome, "203.0.113.10");
        await Record("/en/waters/zuerichsee", Chrome, "203.0.113.11");
        await Record("/de", "Mozilla/5.0 (compatible; Googlebot/2.1)", "66.249.66.1");
        await Record("/wp-login.php", "Mozilla/5.0 (compatible; Googlebot/2.1)", "66.249.66.1", status: 404);
        await Record("/de/alter-link", Chrome, "203.0.113.10", status: 404);

        // Act
        var days = await Command<FlushUsageCommand, int>(new FlushUsageCommand());
        var again = await Command<FlushUsageCommand, int>(new FlushUsageCommand());

        // Assert
        Assert.Equal((1, 0), (days, again));
        var day = await Sql.Read(db => db.UsageDays.SingleAsync(d => d.Date == today));
        Assert.Equal((12, 33, 6, 8), (day.Visitors, day.PageViews, day.BotHits, day.BotNotFound));
        var pages = await Sql.Read(db => db.UsagePages.OrderBy(p => p.Key).Select(p => new { p.Kind, p.Key, p.Language, p.Views }).ToListAsync());
        Assert.Equal([new { Kind = PageKind.DiveSite, Key = "riff-williams", Language = "de", Views = 6 }, new { Kind = PageKind.WaterBody, Key = "zuerichsee", Language = "en", Views = 1 }], pages);
        var sources = await Sql.Read(db => db.UsageSources.OrderBy(s => s.Source).Select(s => new { s.Source, s.Visitors }).ToListAsync());
        Assert.Equal([new { Source = "direct", Visitors = 1 }, new { Source = "google", Visitors = 4 }], sources);
        Assert.Equal(2, await Sql.Read(db => db.UsageDevices.Where(d => d.Device == DeviceClass.Desktop).Select(d => d.Visitors).SingleAsync()));
        Assert.Equal(6, await Sql.Read(db => db.UsageBots.Where(b => b.Bot == "Googlebot").Select(b => b.Hits).SingleAsync()));
        Assert.Equal(["/de/alter-link"], await Sql.Read(db => db.UsageNotFound.Select(n => n.Path).ToListAsync()));
    }

    [SqlFact]
    public async Task Pfade_die_nur_SQL_Server_gleich_sieht_ergeben_eine_Row_mit_der_Summe()
    {
        // Arrange
        var today = new DateOnly(2026, 10, 17);
        await Sql.Arrange(db =>
        {
            db.UsageNotFound.Add(new UsageNotFound { Date = today, Path = "/de/alter-link", Hits = 1 });
            return Task.CompletedTask;
        });
        await Record("/de/Alter-Link", Chrome, "203.0.113.10", status: 404);
        await Record("/de/alter-link ", Chrome, "203.0.113.10", status: 404);
        await Record("/de/ａｌｔｅｒ-link", Chrome, "203.0.113.10", status: 404);

        // Act
        var days = await Command<FlushUsageCommand, int>(new FlushUsageCommand());

        // Assert
        Assert.Equal(1, days);
        var hits = await Sql.Read(db => db.UsageNotFound.Select(n => n.Hits).ToListAsync());
        Assert.Equal([4], hits);
    }

    [SqlFact]
    public async Task Der_Flush_addiert_Minuten_und_Stunden_und_loescht_Minuten_nach_48_Stunden()
    {
        // Arrange
        var now = Sql.Time.Now.UtcDateTime;
        var thisMinute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc);
        var today = new DateOnly(2026, 10, 17);
        await Sql.Arrange(db =>
        {
            db.UsageMinutes.AddRange(
                new UsageMinute { Minute = thisMinute.AddHours(-49), PageViews = 9 },
                new UsageMinute { Minute = thisMinute.AddHours(-47), PageViews = 8 },
                new UsageMinute { Minute = thisMinute, PageViews = 1, Requests = 10, Errors = 1 });
            db.UsageHours.Add(new UsageHour { Date = today, Hour = 12, Visitors = 5, PageViews = 7 });
            db.UsageHourSources.Add(new UsageHourSource { Date = today, Hour = 12, Source = "instagram", Visitors = 2 });
            return Task.CompletedTask;
        });
        await Record("/de", Chrome, "203.0.113.10", "https://www.instagram.com/");
        await Command<RecordResponseCommand, Unit>(new RecordResponseCommand(200));
        await Command<RecordResponseCommand, Unit>(new RecordResponseCommand(500));

        // Act
        await Command<FlushUsageCommand, int>(new FlushUsageCommand());

        // Assert
        var minutes = await Sql.Read(db => db.UsageMinutes.OrderBy(m => m.Minute).Select(m => new { m.PageViews, m.Visitors, m.Requests, m.Errors }).ToListAsync());
        Assert.Equal([new { PageViews = 8, Visitors = 0, Requests = 0, Errors = 0 }, new { PageViews = 2, Visitors = 1, Requests = 12, Errors = 2 }], minutes);
        var hour = await Sql.Read(db => db.UsageHours.SingleAsync());
        Assert.Equal((12, 6, 8), (hour.Hour, hour.Visitors, hour.PageViews));
        Assert.Equal(3, await Sql.Read(db => db.UsageHourSources.Where(s => s.Source == "instagram").Select(s => s.Visitors).SingleAsync()));
    }

    private Task<Unit> Record(string path, string userAgent, string client, string? referer = null, int status = 200) =>
        Command<RecordPageRequestCommand, Unit>(new RecordPageRequestCommand(new PageRequest(path, status, userAgent, referer, null, "tauchplaetze.ch", client, true)));
}
