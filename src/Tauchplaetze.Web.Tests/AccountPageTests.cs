using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text.RegularExpressions;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Accounts.Queries;
using Tauchplaetze.Web.Features.Accounts;

namespace Tauchplaetze.Web.Tests;

public class AccountPageTests : IClassFixture<WebApp>
{
    private readonly WebApp app;

    public AccountPageTests(WebApp app)
    {
        this.app = app;
        app.SignIn.Answer = command => command.Password == "richtiges-passwort"
            ? new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("user-1", "Anna", "de", ["Contributor"]))
            : new SignInOutcome(SignInStatus.Failed);
        app.PersonalData.Answer = _ => new PersonalData("anna@example.org", "Anna", false, "de", ["Contributor"], true, null, [], []);
        app.PersonalData.Yields = true;
        app.MirrorSignIn();
    }

    [Fact]
    public async Task Das_Profil_zeigt_das_Formular_auch_wenn_die_Datenbank_asynchron_antwortet_Fehler_vom_23_10_2026()
    {
        // Arrange
        using var browser = app.Browser();
        using var _ = await SignIn(browser, "/de/account/sign-in", "richtiges-passwort");

        // Act
        using var profile = await browser.GetAsync("/de/account/profile", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.Matches("name=\"Input.DisplayName\"[^>]*value=\"Anna\"|value=\"Anna\"[^>]*name=\"Input.DisplayName\"", await profile.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Nach_der_Anmeldung_fuehrt_die_Seite_zurueck_und_das_Profil_ist_offen()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await SignIn(browser, "/de/account/sign-in?returnUrl=%2Fde%2Ftauchplaetze", "richtiges-passwort");
        using var profile = await browser.GetAsync("/de/account/profile", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/de/tauchplaetze", new Uri(new Uri("https://localhost"), response.Headers.Location!).AbsolutePath);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.Contains("Anna", VisibleText.Of(await profile.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task Ein_falsches_Passwort_zeigt_einen_Hinweis_und_setzt_kein_Cookie()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await SignIn(browser, "/fr/account/sign-in", "falsch");
        using var profile = await browser.GetAsync("/fr/account/profile", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("E-mail ou mot de passe incorrect.", VisibleText.Of(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
        Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
        Assert.StartsWith("/fr/account/sign-in?returnUrl=", profile.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Der_vierte_Anmeldeversuch_in_einer_Stunde_landet_beim_Limit()
    {
        // Arrange
        using var limited = app.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Accounts:RateLimit:SignInPerHour"] = "3" })));
        using var browser = limited.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        var responses = new List<HttpResponseMessage>();

        // Act
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            responses.Add(await SignIn(browser, "/it/account/sign-in", "falsch"));
        }

        using var limitPage = await browser.GetAsync(responses[3].Headers.Location, TestContext.Current.CancellationToken);

        // Assert
        Assert.All(responses.Take(3), r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(HttpStatusCode.SeeOther, responses[3].StatusCode);
        Assert.Equal("/it/account/sign-in?limit=1", responses[3].Headers.Location?.OriginalString);
        Assert.Contains("Troppi tentativi dalla tua connessione.", VisibleText.Of(await limitPage.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task Abmelden_ohne_Antiforgery_Token_wird_abgewiesen()
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser, "/de/account/sign-in", "richtiges-passwort");

        // Act
        using var response = await browser.PostAsync("/de/account/sign-out", new FormUrlEncodedContent([]), TestContext.Current.CancellationToken);
        using var profile = await browser.GetAsync("/de/account/profile", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
    }

    [Fact]
    public async Task Abmelden_mit_dem_Token_aus_dem_Menue_meldet_ab()
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser, "/de/account/sign-in", "richtiges-passwort");
        var page = await browser.GetStringAsync("/de/account/profile", TestContext.Current.CancellationToken);
        var token = System.Text.RegularExpressions.Regex.Match(page, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;

        // Act
        using var response = await browser.PostAsync("/de/account/sign-out", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }), TestContext.Current.CancellationToken);
        using var profile = await browser.GetAsync("/de/account/profile", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
    }

    [Fact]
    public async Task Ein_gesperrtes_Konto_bekommt_dieselbe_Antwort_wie_ein_falsches_Passwort()
    {
        // Arrange
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.LockedOut);
        using var browser = app.Browser();

        // Act
        using var response = await SignIn(browser, "/de/account/sign-in", "egal");

        // Assert
        var text = VisibleText.Of(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Contains("E-Mail oder Passwort stimmt nicht.", text);
    }

    [Fact]
    public async Task Die_Anmeldung_mit_Passkey_bleibt_auch_nach_dem_Sprachwechsel_eine_mit_Passkey()
    {
        // Arrange
        app.SignInWithPasskey.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("mod-1", "Anna", "de", [Roles.Moderator], WithPasskey: true));
        app.SignedIn.Answer = query => query.WithPasskey ? new SignedInAccount(query.UserId, "Anna", "en", [Roles.Moderator], WithPasskey: true) : null;
        using var browser = app.Browser();

        // Act
        using var signIn = await WebApp.Submit(browser, "/de/account/sign-in", "sign-in-passkey", new() { ["Credential"] = "{}" }, TestContext.Current.CancellationToken);
        using var switched = await browser.GetAsync("/en/account/language?returnUrl=%2Fen", TestContext.Current.CancellationToken);
        using var passkeys = await browser.GetAsync("/en/account/passkeys", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.OK, passkeys.StatusCode);
    }

    [Fact]
    public async Task Moderation_ohne_Passkey_landet_nach_dem_Passwort_auf_der_Seite_zum_Einrichten()
    {
        // Arrange
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("mod-1", "Anna", "de", [Roles.Moderator]), PasskeyMissing: true);
        app.Passkeys.Answer = _ => new AccountPasskeys([], Expected: true);
        using var browser = app.Browser();

        // Act
        using var response = await SignIn(browser, "/de/account/sign-in?returnUrl=%2Fadmin", "egal");
        using var page = await browser.GetAsync(response.Headers.Location, TestContext.Current.CancellationToken);

        // Assert
        Assert.EndsWith("/de/account/passkeys", response.Headers.Location?.OriginalString);
        Assert.Contains("Bitte richte einen Passkey ein.", VisibleText.Of(await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task Eine_Passkey_Aufgabe_ohne_Antiforgery_Token_gibt_es_nicht()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.PostAsync("/de/account/sign-in/passkey-options", new FormUrlEncodedContent([]), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/de/tauchplaetze", "/de/tauchplaetze")]
    [InlineData("https://boese.example/", "/de")]
    [InlineData("//boese.example/", "/de")]
    [InlineData("/\\boese.example", "/de")]
    [InlineData("/\t/boese.example", "/de")]
    [InlineData("/\n/boese.example", "/de")]
    [InlineData(null, "/de")]
    public void Nach_der_Anmeldung_und_dem_Sprachwechsel_geht_es_nur_auf_lokale_Pfade(string? returnUrl, string expected)
    {
        // Act
        var target = AccountCookie.SafeReturnUrl(returnUrl, "/de");

        // Assert
        Assert.Equal(expected, target);
    }

    [Fact]
    public async Task Die_gewaehlte_Sprache_gilt_beim_naechsten_Besuch_statt_der_Sprache_des_Browsers()
    {
        // Arrange
        using var browser = app.Browser();
        browser.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US");
        using var _ = await SignIn(browser, "/en/account/sign-in", "richtiges-passwort");
        app.SignedIn.Answer = query => new SignedInAccount(query.UserId, "Anna", app.SetCulture.LastQuery?.Culture ?? "en", ["Contributor"]);
        var page = await browser.GetStringAsync("/en/dive-sites", TestContext.Current.CancellationToken);
        var link = WebUtility.HtmlDecode(Regex.Match(page, "href=\"(/de/account/language[^\"]*)\"").Groups[1].Value);

        // Act
        using var switched = await browser.GetAsync(link, TestContext.Current.CancellationToken);
        using var visit = await browser.GetAsync("/", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("/de/tauchplaetze", switched.Headers.Location?.OriginalString);
        Assert.Equal(new SetPreferredCultureCommand("user-1", "de"), app.SetCulture.LastQuery);
        Assert.Equal("/de", visit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Ohne_Anmeldung_fuehrt_der_Sprachwechsel_direkt_auf_die_Seite()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var page = await browser.GetStringAsync("/en/dive-sites", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("href=\"/de/tauchplaetze\"", page);
        Assert.DoesNotContain("/account/language", page);
    }

    private static Task<HttpResponseMessage> SignIn(HttpClient browser, string path, string password) =>
        WebApp.Submit(browser, path, "sign-in", new() { ["Input.Email"] = "anna@example.org", ["Input.Password"] = password }, TestContext.Current.CancellationToken);
}
