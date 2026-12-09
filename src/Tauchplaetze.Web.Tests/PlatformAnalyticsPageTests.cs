using System.Net;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Analytics;

namespace Tauchplaetze.Web.Tests;

/// <remarks>`cms.md`, «Analyse».</remarks>
public class PlatformAnalyticsPageTests : IClassFixture<WebApp>
{
    private readonly WebApp app;

    public PlatformAnalyticsPageTests(WebApp app)
    {
        this.app = app;
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("admin-1", "Admin", "de", [Roles.Admin]));
        app.MirrorSignIn();
    }

    [Fact]
    public async Task Die_Analyse_zeigt_Admins_Kennzahlen_und_Plaetze_und_ohne_Zahlen_einen_Hinweis()
    {
        // Arrange
        using var browser = app.Browser();
        using var signIn = await WebApp.Submit(browser, "/de/account/sign-in", "sign-in",
            new() { ["Input.Email"] = "admin@example.org", ["Input.Password"] = "passwort" }, TestContext.Current.CancellationToken);
        DateOnly[] days = [new(2026, 12, 8), new(2026, 12, 9)];
        app.UsageReport.Answer = query => query.AdminId == "admin-1" ? new UsageReport(
            days,
            new UsageTotals(5, 1234, 40, 7, 0.6, 0.03),
            [2, 3],
            [600, 634],
            [20, 27],
            [new UsageCount("google", 3), new UsageCount("tauchclub-beispiel.ch", 1)],
            [new UsageCount(nameof(DeviceClass.Mobile), 3), new UsageCount(nameof(DeviceClass.Desktop), 2)],
            [new UsageSite("riff-williams", "Riff Williams", 80, [30, 50])],
            [new UsageCount(nameof(PageKind.Start), 100)],
            [new UsageCount("de", 1000)],
            [new UsageCount("Googlebot", 30), new UsageCount("other", 10)],
            [new UsageCount("/de/alter-link", 2)]) : null;
        var withDataHtml = await browser.GetStringAsync("/admin/plattform/analyse", TestContext.Current.CancellationToken);
        var withData = VisibleText.Of(withDataHtml);
        app.UsageReport.Answer = _ => new UsageReport(days, new UsageTotals(0, 0, 0, 0, null, null), [0, 0], [0, 0], [0, 0], [], [], [], [], [], [], []);

        // Act
        var empty = await browser.GetStringAsync("/admin/plattform/analyse", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);
        Assert.Matches("Seitenaufrufe 1.234 Anteil Handy 60 ?% Anteil Bots 3 ?%", withData);
        Assert.Contains("Bots auf unbekannten Adressen 7", withData);
        Assert.Contains("Riff Williams", withData);
        Assert.Contains("Google 3", withData);
        Assert.Contains("tauchclub-beispiel.ch 1", withData);
        Assert.Contains("Andere Bots 10", withData);
        Assert.Contains("/de/alter-link 2", withData);
        Assert.Contains("data-chart=\"days-humans-bots\"", withDataHtml);
        Assert.Contains("data-empty", empty);
    }

    [Fact]
    public async Task Live_zeigt_die_letzten_fuenf_Minuten_mit_Fehlerquote_und_markiert_Deploys_anders_als_Neustarts()
    {
        // Arrange
        using var browser = app.Browser();
        using var signIn = await WebApp.Submit(browser, "/de/account/sign-in", "sign-in",
            new() { ["Input.Email"] = "admin@example.org", ["Input.Password"] = "passwort" }, TestContext.Current.CancellationToken);
        var first = new DateTime(2026, 12, 9, 18, 1, 0);
        var minute = new LiveCounts(3, 2, 1, 0, 0, 20, 1);
        app.LiveUsage.Answer = query => query.AdminId == "admin-1" ? new LiveUsage(
            [.. Enumerable.Range(0, 60).Select(i => first.AddMinutes(i))],
            [.. Enumerable.Repeat(minute, 60)],
            new LiveCounts(15, 10, 5, 0, 0, 100, 5),
            [.. Enumerable.Range(0, 24).Select(i => first.Date.AddHours(i))],
            [.. Enumerable.Repeat(minute, 24)],
            [new UsageSeries("instagram", 4, [.. Enumerable.Range(0, 24).Select(i => i == 19 ? 4 : 0)])],
            [new AppStartMarker(first.AddMinutes(10), "9f451fa0123", true), new AppStartMarker(first.AddMinutes(30), "9f451fa0123", false)]) : null;

        // Act
        var html = await browser.GetStringAsync("/admin/plattform/analyse", TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Matches("Seitenaufrufe 15 Besucher 10 Anfragen 100 Fehler \\(5xx\\) 5 Fehlerquote 5 ?%", text);
        Assert.Contains("18:11 Deploy 9f451fa · 18:31 Neustart", text);
        Assert.Equal(6, html.Split("data-marker=\"deploy\"").Length - 1);
        Assert.Equal(6, html.Split("data-marker=\"restart\"").Length - 1);
        Assert.Contains("Instagram 4", text);
        Assert.Contains("data-chart=\"live-humans-bots\"", html);
        Assert.Contains("data-chart=\"day-humans-bots\"", html);
        Assert.Contains("Menschen (Seitenaufrufe)", text);
    }
}
