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
            [new UsageCount("google", 3), new UsageCount("tauchclub-beispiel.ch", 1)],
            [new UsageCount(nameof(DeviceClass.Mobile), 3), new UsageCount(nameof(DeviceClass.Desktop), 2)],
            [new UsageSite("riff-williams", "Riff Williams", 80, [30, 50])],
            [new UsageCount(nameof(PageKind.Start), 100)],
            [new UsageCount("de", 1000)],
            [new UsageCount("Googlebot", 30), new UsageCount("other", 10)],
            [new UsageCount("/de/alter-link", 2)]) : null;
        var withData = VisibleText.Of(await browser.GetStringAsync("/admin/plattform/analyse", TestContext.Current.CancellationToken));
        app.UsageReport.Answer = _ => new UsageReport(days, new UsageTotals(0, 0, 0, 0, null, null), [0, 0], [0, 0], [], [], [], [], [], [], []);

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
        Assert.Contains("data-empty", empty);
    }
}
