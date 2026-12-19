using Tauchplaetze.Core.CrossCutting.Hosting;
using Tauchplaetze.Core.Features.Analytics;

namespace Tauchplaetze.Core.Tests.Features.Analytics;

/// <remarks>Story 011, «Wie gezählt wird» und «Grenzen gegen Wachstum».</remarks>
public class UsageCollectorTests
{
    private const string Iphone = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1";

    private const string Chrome = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private const string Googlebot = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";

    private static readonly DateTimeOffset Morning = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Derselbe_Besucher_zaehlt_pro_Tag_einmal_mit_Herkunft_und_Geraet_seines_ersten_Aufrufs_auch_ueber_einen_Flush_hinweg()
    {
        // Arrange
        var collector = new UsageCollector();

        // Act
        collector.Record(Page("/de", Iphone, "203.0.113.7", referer: "https://www.google.ch/"), Morning);
        collector.Record(Page("/de/tauchplaetze/riff-williams", Iphone, "203.0.113.7", referer: "https://tauchplaetze.ch/de"), Morning.AddMinutes(1));
        var first = Assert.Single(collector.TakeBatch());
        collector.Record(Page("/de/tauchplaetze/riff-williams", Iphone, "203.0.113.7"), Morning.AddHours(2));
        collector.Record(Page("/de", Chrome, "203.0.113.7"), Morning.AddHours(2));
        var second = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal((1, 2), (first.Visitors, first.PageViews));
        Assert.Equal(new Dictionary<string, int> { ["google"] = 1 }, first.Sources);
        Assert.Equal(new Dictionary<DeviceClass, int> { [DeviceClass.Mobile] = 1 }, first.Devices);
        Assert.Equal((1, 2), (second.Visitors, second.PageViews));
        Assert.Equal(new Dictionary<DeviceClass, int> { [DeviceClass.Desktop] = 1 }, second.Devices);
        Assert.Equal(1, second.Pages[new PageHit(PageKind.DiveSite, "riff-williams", "de")]);
    }

    [Fact]
    public void Am_naechsten_Schweizer_Tag_zaehlt_derselbe_Besucher_wieder()
    {
        // Arrange
        var collector = new UsageCollector();
        var lateEvening = new DateTimeOffset(2026, 12, 9, 22, 30, 0, TimeSpan.Zero);

        // Act
        collector.Record(Page("/de", Iphone, "203.0.113.7"), lateEvening);
        collector.Record(Page("/de", Iphone, "203.0.113.7"), lateEvening.AddHours(1));
        var batch = collector.TakeBatch();

        // Assert
        Assert.Equal([(new DateOnly(2026, 12, 9), 1), (new DateOnly(2026, 12, 10), 1)], batch.Select(d => (d.Date, d.Visitors)));
    }

    [Fact]
    public void Bots_zaehlen_pro_Name_aber_nie_als_Besucher_oder_Seitenaufruf()
    {
        // Arrange
        var collector = new UsageCollector();

        // Act
        collector.Record(Page("/de/tauchplaetze/riff-williams", Googlebot, "66.249.66.1", acceptsHtml: false), Morning);
        collector.Record(Page("/fr", Googlebot, "66.249.66.1"), Morning);
        collector.Record(Page("/de", "", "198.51.100.1"), Morning);
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal((0, 0, 3), (day.Visitors, day.PageViews, day.BotHits));
        Assert.Equal(new Dictionary<string, int> { ["Googlebot"] = 2, [BotDetector.Other] = 1 }, day.Bots);
        Assert.Empty(day.Pages);
        Assert.Empty(day.Sources);
    }

    [Fact]
    public void Ein_Bot_mit_404_erhoeht_nur_den_Tageszaehler()
    {
        // Arrange
        var collector = new UsageCollector();

        // Act
        collector.Record(Page("/wp-login.php", Googlebot, "66.249.66.1", status: 404), Morning);
        collector.Record(Page("/de/tauchplaetze/erfunden", "python-requests/2.32", "198.51.100.1", status: 404), Morning);
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal(2, day.BotNotFound);
        Assert.Equal((0, 0, 0), (day.Visitors, day.PageViews, day.BotHits));
        Assert.Empty(day.Bots);
        Assert.Empty(day.NotFound);
        Assert.Empty(day.Pages);
    }

    [Fact]
    public void Ein_Mensch_mit_404_zaehlt_nur_den_Pfad_ohne_Seitenaufruf_und_ohne_Dateien_des_Browsers()
    {
        // Arrange
        var collector = new UsageCollector();

        // Act
        collector.Record(Page("/de/tauchplaetze/alter-link", Chrome, "203.0.113.7", status: 404), Morning);
        collector.Record(Page("/de/tauchplaetze/alter-link", Iphone, "203.0.113.8", status: 404), Morning);
        collector.Record(Page("/favicon.ico", Chrome, "203.0.113.7", status: 404, acceptsHtml: false), Morning);
        collector.Record(Page("/admin/unbekannt", Chrome, "203.0.113.7", status: 404), Morning);
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal(new Dictionary<string, int> { ["/de/tauchplaetze/alter-link"] = 2 }, day.NotFound);
        Assert.Equal((0, 0, 0), (day.Visitors, day.PageViews, day.BotNotFound));
        Assert.Empty(day.Pages);
    }

    [Fact]
    public void Ein_404_zaehlt_ohne_Gross_und_Kleinschreibung_und_ohne_Leerzeichen_am_Ende()
    {
        // Arrange
        var collector = new UsageCollector();

        // Act
        collector.Record(Page("/de/Alter-Link", Chrome, "203.0.113.7", status: 404), Morning);
        collector.Record(Page("/de/alter-link ", Chrome, "203.0.113.7", status: 404), Morning);
        collector.Record(Page("/de/alter-link", Chrome, "203.0.113.7", status: 404), Morning);
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal(new Dictionary<string, int> { ["/de/alter-link"] = 3 }, day.NotFound);
    }

    [Fact]
    public void Ein_Scanner_mit_dem_User_Agent_eines_Browsers_zaehlt_als_Bot_404()
    {
        // Arrange
        var collector = new UsageCollector();

        // Act
        collector.Record(Page("/wp-login.php", Chrome, "198.51.100.1", status: 404), Morning);
        collector.Record(Page("/.env", Chrome, "198.51.100.1", status: 404), Morning);
        collector.Record(Page("/de/tauchplaetze/alter-link", Chrome, "203.0.113.7", status: 404), Morning);
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal(2, day.BotNotFound);
        Assert.Equal(["/de/tauchplaetze/alter-link"], day.NotFound.Keys);
    }

    [Fact]
    public void Nicht_gefunden_haelt_hoechstens_200_Pfade_pro_Tag_mit_hoechstens_200_Zeichen()
    {
        // Arrange
        var collector = new UsageCollector();
        var longPath = "/" + new string('x', 300);

        // Act
        collector.Record(Page(longPath, Chrome, "203.0.113.7", status: 404), Morning);
        for (var i = 0; i < 250; i++)
        {
            collector.Record(Page($"/fehlt-{i}", Chrome, "203.0.113.7", status: 404), Morning);
        }

        var first = Assert.Single(collector.TakeBatch());
        collector.Record(Page("/fehlt-0", Chrome, "203.0.113.7", status: 404), Morning.AddHours(1));
        collector.Record(Page("/fehlt-249", Chrome, "203.0.113.7", status: 404), Morning.AddHours(1));
        var second = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal(200, first.NotFound.Count);
        Assert.Equal(200, first.NotFound.Keys.Single(p => p.StartsWith("/xxx", StringComparison.Ordinal)).Length);
        Assert.Equal(["/fehlt-0"], second.NotFound.Keys);
    }

    [Fact]
    public void Eingeloggte_Admins_zaehlen_nie()
    {
        // Arrange
        var collector = new UsageCollector();

        // Act
        collector.Record(Page("/de", Chrome, "203.0.113.7") with { IsAdmin = true }, Morning);
        collector.Record(Page("/de/alter-link", Chrome, "203.0.113.7", status: 404) with { IsAdmin = true }, Morning);

        // Assert
        Assert.Empty(collector.TakeBatch());
    }

    [Fact]
    public void Andere_Statuscodes_und_Seiten_ohne_Sprache_zaehlen_nicht()
    {
        // Arrange
        var collector = new UsageCollector();

        // Act
        collector.Record(Page("/de", Chrome, "203.0.113.7", status: 500), Morning);
        collector.Record(Page("/de/account/sign-in", Chrome, "203.0.113.7"), Morning);
        collector.Record(Page("/admin", Chrome, "203.0.113.7"), Morning);

        // Assert
        Assert.Empty(collector.TakeBatch());
    }

    [Fact]
    public void Ein_zurueckgelegter_Batch_addiert_sich_zu_den_neuen_Zahlen()
    {
        // Arrange
        var collector = new UsageCollector();
        collector.Record(Page("/de", Chrome, "203.0.113.7"), Morning);
        var failed = collector.TakeBatch();
        collector.Record(Page("/de", Iphone, "203.0.113.8"), Morning);

        // Act
        collector.Restore(failed);
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal((2, 2), (day.Visitors, day.PageViews));
        Assert.Equal(2, day.Pages[new PageHit(PageKind.Start, "", "de")]);
    }

    [Fact]
    public void Nach_zu_vielen_gescheiterten_Flushs_in_Folge_faellt_der_Batch_weg_neuere_Zahlen_bleiben()
    {
        // Arrange
        var collector = new UsageCollector();
        collector.Record(Page("/de", Chrome, "203.0.113.7"), Morning);
        FailRepeatedly(collector, AnalyticsRules.FlushAttempts - 1);
        var last = collector.TakeBatch();
        collector.Record(Page("/de", Iphone, "203.0.113.8"), Morning);

        // Act
        var kept = collector.Failed(last);
        var next = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.False(kept);
        Assert.Equal((1, 1), (next.Visitors, next.PageViews));
    }

    [Fact]
    public void Ein_abgebrochener_Flush_zaehlt_nicht_als_Fehlversuch()
    {
        // Arrange
        var collector = new UsageCollector();
        collector.Record(Page("/de", Chrome, "203.0.113.7"), Morning);
        FailRepeatedly(collector, AnalyticsRules.FlushAttempts - 1);

        // Act
        collector.Restore(collector.TakeBatch());
        collector.Restore(collector.TakeBatch());
        var kept = collector.Failed(collector.TakeBatch());

        // Assert
        Assert.False(kept);
    }

    [Fact]
    public void Ein_erfolgreicher_Flush_setzt_die_Fehlversuche_zurueck()
    {
        // Arrange
        var collector = new UsageCollector();
        collector.Record(Page("/de", Chrome, "203.0.113.7"), Morning);
        FailRepeatedly(collector, AnalyticsRules.FlushAttempts - 1);

        // Act
        collector.Written();
        var kept = collector.Failed(collector.TakeBatch());

        // Assert
        Assert.True(kept);
        Assert.Equal(1, Assert.Single(collector.TakeBatch()).PageViews);
    }

    [Fact]
    public void Nach_5000_Seiten_pro_Tag_zaehlen_neue_Seiten_als_andere_bekannte_weiter_einzeln()
    {
        // Arrange
        var collector = new UsageCollector();
        for (var i = 0; i < AnalyticsRules.PagesPerDay; i++)
        {
            collector.Record(Page($"/de/tauchplaetze/platz-{i}", Chrome, "203.0.113.7"), Morning);
        }

        collector.TakeBatch();

        // Act
        collector.Record(Page("/de/tauchplaetze/platz-0", Chrome, "203.0.113.7"), Morning);
        collector.Record(Page("/de/tauchplaetze/neu", Chrome, "203.0.113.7"), Morning);
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal(
            new Dictionary<PageHit, int> { [new PageHit(PageKind.DiveSite, "platz-0", "de")] = 1, [new PageHit(PageKind.Other, "", "de")] = 1 },
            day.Pages);
    }

    [Fact]
    public void Nach_300_Herkuenften_pro_Tag_zaehlen_neue_Herkuenfte_als_andere_bekannte_weiter_einzeln()
    {
        // Arrange
        var collector = new UsageCollector();
        for (var i = 0; i < AnalyticsRules.SourcesPerDay; i++)
        {
            collector.Record(Page("/de", Chrome, $"198.51.100.{i}", referer: $"https://site-{i}.example/"), Morning);
        }

        collector.TakeBatch();

        // Act
        collector.Record(Page("/de", Chrome, "203.0.113.1", referer: "https://site-0.example/"), Morning);
        collector.Record(Page("/de", Chrome, "203.0.113.2", referer: "https://neu.example/"), Morning);
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        Assert.Equal(new Dictionary<string, int> { ["site-0.example"] = 1, [SourceClassifier.Other] = 1 }, day.Sources);
    }

    [Fact]
    public void Minuten_und_Stunden_zaehlen_Aufrufe_Besucher_Bots_404_und_Fehler_in_UTC_und_Schweizer_Stunde()
    {
        // Arrange
        var collector = new UsageCollector();
        var at = Morning.AddSeconds(30);

        // Act
        collector.Record(Page("/de", Iphone, "203.0.113.7", referer: "https://www.instagram.com/"), at);
        collector.Record(Page("/de/echolot", Iphone, "203.0.113.7"), at);
        collector.Record(Page("/de", Googlebot, "66.249.66.1"), at);
        collector.Record(Page("/wp-login.php", Chrome, "198.51.100.1", status: 404), at);
        collector.Record(Page("/de/alter-link", Chrome, "203.0.113.8", status: 404), at);
        collector.RecordResponse(200, at);
        collector.RecordResponse(503, at);
        collector.Record(Page("/de", Chrome, "203.0.113.9"), Morning.AddMinutes(1));
        var day = Assert.Single(collector.TakeBatch());

        // Assert
        var minute = day.Minutes[new DateTime(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc)];
        Assert.Equal((2, 1, 1, 1, 1, 2, 1), (minute.PageViews, minute.Visitors, minute.BotHits, minute.BotNotFound, minute.NotFound, minute.Requests, minute.Errors));
        Assert.Equal(1, day.Minutes[new DateTime(2026, 12, 9, 8, 1, 0, DateTimeKind.Utc)].PageViews);
        var hour = Assert.Single(day.Hours);
        Assert.Equal(9, hour.Key);
        Assert.Equal((2, 3), (hour.Value.Visitors, hour.Value.PageViews));
        Assert.Equal(new Dictionary<string, int> { ["instagram"] = 1, ["direct"] = 1 }, hour.Value.Sources);
    }

    private static void FailRepeatedly(UsageCollector collector, int times)
    {
        for (var i = 0; i < times; i++)
        {
            collector.Failed(collector.TakeBatch());
        }
    }

    private static PageRequest Page(string path, string userAgent, string client, int status = 200, string? referer = null, bool acceptsHtml = true) =>
        new(path, status, userAgent, referer, null, "tauchplaetze.ch", client, acceptsHtml);
}
