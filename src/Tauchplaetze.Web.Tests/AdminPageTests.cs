using Tauchplaetze.Core.Features.Analytics;
using System.Net;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.Editorial.Commands;
using Tauchplaetze.Core.Features.Editorial.Queries;
using Tauchplaetze.Core.Features.Mail;

namespace Tauchplaetze.Web.Tests;

public class AdminPageTests : IClassFixture<WebApp>
{
    private readonly WebApp app;

    public AdminPageTests(WebApp app)
    {
        this.app = app;
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("user-1", "Lucie", "fr", [Roles.Contributor]));
        app.MirrorSignIn();
        app.MailQueue.Answer = _ => null;
    }

    [Fact]
    public async Task Ohne_Anmeldung_fuehrt_die_Redaktion_zur_Anmeldung()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync("/admin/plaetze", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/de/account/sign-in?returnUrl=%2Fadmin%2Fplaetze", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Die_Moderation_spricht_die_Sprache_aus_dem_Profil()
    {
        // Arrange
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("mod-1", "Lucie", "fr", [Roles.Moderator]));
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        using var response = await browser.GetAsync("/admin", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Bonjour Lucie", VisibleText.Of(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task Mitwirkende_sehen_die_Vorschlaege_nicht()
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        using var response = await browser.GetAsync("/admin/vorschlaege", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain("Vérifier les propositions", VisibleText.Of(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
    }

    [Theory]
    [InlineData("/admin/plaetze/neu")]
    [InlineData("/admin/plaetze/6f1c2a52-3c1e-4c55-9d0a-0f7f3f7b9d11")]
    public async Task Mitwirkende_bearbeiten_und_schlagen_Plaetze_auf_der_Website_vor_der_Editor_im_CMS_bleibt_der_Moderation(string path)
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        using var response = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Mitwirkende_sehen_ihre_Vorschlaege_im_Profil_mit_Status_und_der_Begruendung_einer_Ablehnung()
    {
        // Arrange
        app.MyProposals.Answer = query => query.UserId == "user-1"
            ? [
                new MyProposal(Guid.NewGuid(), Guid.NewGuid(), "Ermitage", 4, RevisionStatus.Pending, DateTimeOffset.UtcNow, null, "Tiefe ergänzt", null),
                new MyProposal(Guid.NewGuid(), Guid.NewGuid(), "Bocchiaplatz", 2, RevisionStatus.Rejected, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, "Quelle fehlt."),
            ]
            : [];
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        var text = VisibleText.Of(await browser.GetStringAsync("/fr/account/proposals", TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("Ermitage", text);
        Assert.Contains("Retirer", text);
        Assert.Contains("Justification de la modération: Quelle fehlt.", text);
    }

    [Fact]
    public async Task Ein_wartender_Vorschlag_laesst_sich_im_Profil_zurueckziehen()
    {
        // Arrange
        var revision = Guid.NewGuid();
        app.MyProposals.Answer = _ => [new MyProposal(revision, Guid.NewGuid(), "Ermitage", 4, RevisionStatus.Pending, DateTimeOffset.UtcNow, null, null, null, "ermitage-kuesnacht")];
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        using var response = await WebApp.Submit(browser, "/fr/account/proposals", "withdraw",
            new() { ["RevisionId"] = revision.ToString() }, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new WithdrawRevisionCommand("user-1", revision), app.Withdraw.LastQuery);
        Assert.Contains("/fr/sites-de-plongee/ermitage-kuesnacht", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("/admin")]
    [InlineData("/admin/plaetze")]
    [InlineData("/admin/vorschlaege")]
    [InlineData("/admin/konten")]
    [InlineData("/admin/plaetze/0190d6f2-0000-7000-8000-000000000001/versionen")]
    [InlineData("/admin/fuellstationen")]
    [InlineData("/admin/fuellstationen/0190d6f2-0000-7000-8000-000000000001/versionen")]
    public async Task Mitwirkende_kommen_nicht_in_die_Moderation(string path)
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        using var response = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/admin/plattform/konten")]
    [InlineData("/admin/plattform/konten/spam-1")]
    [InlineData("/admin/plattform/prognose")]
    [InlineData("/admin/plattform/jobs")]
    [InlineData("/admin/plattform/queues")]
    [InlineData("/admin/plattform/inhalt")]
    [InlineData("/admin/plattform/analyse")]
    public async Task Die_Plattform_ist_nur_fuer_Admins_auch_nicht_fuer_die_Moderation(string path)
    {
        // Arrange
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("mod-1", "Lucie", "fr", [Roles.Moderator]));
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        using var response = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Moderator, false)]
    [InlineData(Roles.Admin, true)]
    public async Task Die_Gruppe_Plattform_im_Menue_und_ihre_Kacheln_auf_der_Uebersicht_sehen_nur_Admins(string role, bool visible)
    {
        // Arrange
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("staff-1", "Lucie", "de", [role]));
        var now = new DateTime(2026, 12, 9, 18, 0, 0);
        app.LiveUsage.Answer = _ => new LiveUsage(
            [.. Enumerable.Range(0, 60).Select(i => now.AddMinutes(i - 59))], [.. Enumerable.Repeat(LiveCounts.None, 60)], LiveCounts.None,
            [.. Enumerable.Range(0, 24).Select(i => now.AddHours(i - 23))], [.. Enumerable.Repeat(LiveCounts.None, 24)], [], []);
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        var html = await browser.GetStringAsync("/admin", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(visible, html.Contains("href=\"/admin/plattform/prognose\""));
        Assert.Equal(visible, html.Contains("data-platform"));
        Assert.Equal(visible, html.Contains("data-tile=\"jobs\""));
        Assert.Equal(visible, html.Contains("data-dashboard-traffic"));
        Assert.Equal(!visible, html.Contains("href=\"/admin/konten\""));
    }

    [Theory]
    [InlineData("/admin/meine-vorschlaege", "/fr/account/proposals", HttpStatusCode.Redirect)]
    [InlineData("/admin/prognose", "/admin/plattform/prognose", HttpStatusCode.MovedPermanently)]
    [InlineData("/platform", "/admin", HttpStatusCode.MovedPermanently)]
    [InlineData("/admin/plattform", "/admin", HttpStatusCode.MovedPermanently)]
    [InlineData("/platform/konten", "/admin/plattform/konten", HttpStatusCode.MovedPermanently)]
    [InlineData("/platform/konten/spam-1", "/admin/plattform/konten/spam-1", HttpStatusCode.MovedPermanently)]
    [InlineData("/platform/prognose", "/admin/plattform/prognose", HttpStatusCode.MovedPermanently)]
    [InlineData("/platform/jobs", "/admin/plattform/jobs", HttpStatusCode.MovedPermanently)]
    [InlineData("/platform/queues", "/admin/plattform/queues", HttpStatusCode.MovedPermanently)]
    [InlineData("/platform/inhalt", "/admin/plattform/inhalt", HttpStatusCode.MovedPermanently)]
    public async Task Alte_Adressen_aus_dem_CMS_leiten_auf_den_neuen_Ort(string old, string expected, HttpStatusCode status)
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        using var response = await browser.GetAsync(old, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Ein_Cookie_mit_einem_Konto_das_es_in_der_Datenbank_nicht_mehr_gibt_fuehrt_zur_Anmeldung()
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser);
        app.SignedIn.Answer = _ => null;

        // Act
        using var response = await browser.GetAsync("/fr/account/proposals", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/fr/account/sign-in", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Neue_Rollen_aus_der_Datenbank_gelten_ohne_neue_Anmeldung()
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser);
        app.SignedIn.Answer = query => new SignedInAccount(query.UserId, "Lucie", "fr", [Roles.Moderator]);

        // Act
        using var response = await browser.GetAsync("/admin", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Die_Mail_Queue_zeigt_Admins_die_Zahlen_und_ohne_Ergebnis_eine_Meldung_statt_eines_Ladebalkens()
    {
        // Arrange
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("admin-1", "Marc", "de", [Roles.Admin]));
        using var browser = app.Browser();
        await SignIn(browser);
        app.MailQueue.Answer = query => query.AdminId == "admin-1" ? new MailQueueStatus(3, 1, []) : null;
        var withStatus = await browser.GetStringAsync("/admin/plattform/queues", TestContext.Current.CancellationToken);
        app.MailQueue.Answer = _ => null;

        // Act
        var withoutStatus = await browser.GetStringAsync("/admin/plattform/queues", TestContext.Current.CancellationToken);

        // Assert
        Assert.Matches("data-count=\"waiting\"[^>]*>3<", withStatus);
        Assert.DoesNotContain("data-no-data", withStatus);
        Assert.Contains("data-no-data", withoutStatus);
        Assert.DoesNotContain("mud-progress-linear", withoutStatus);
    }

    [Fact]
    public async Task Die_Plattform_mit_der_Mail_Queue_ist_nur_fuer_Admins()
    {
        // Arrange
        using var anonymous = app.Browser();
        using var contributor = app.Browser();
        await SignIn(contributor);

        // Act
        using var withoutSignIn = await anonymous.GetAsync("/admin/plattform/queues", TestContext.Current.CancellationToken);
        using var asContributor = await contributor.GetAsync("/admin/plattform/queues", TestContext.Current.CancellationToken);

        // Assert
        Assert.StartsWith("/de/account/sign-in?returnUrl=%2Fadmin%2Fplattform%2Fqueues", withoutSignIn.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Forbidden, asContributor.StatusCode);
    }

    [Theory]
    [InlineData("/de/site/riff-williams", "/de/tauchplaetze/riff-williams")]
    [InlineData("/it/site/riff-williams", "/it/siti-di-immersione/riff-williams")]
    public async Task Der_Link_aus_Mail_und_CMS_fuehrt_auf_den_Platz_in_der_Sprache(string link, string expected)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync(link, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location?.OriginalString);
    }

    private static async Task SignIn(HttpClient browser)
    {
        using var response = await WebApp.Submit(browser, "/fr/account/sign-in", "sign-in",
            new() { ["Input.Email"] = "lucie@example.org", ["Input.Password"] = "passwort" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
}
