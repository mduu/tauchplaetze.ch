using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Media.Queries;
using Tauchplaetze.Web.CrossCutting.RateLimiting;

namespace Tauchplaetze.Web.Tests;

public class EgressTests
{
    private const string Page = "/de/gewaesser";

    private const string Photo = "/media/0198c3a2-7b1e-7c4d-9a54-3f2b8d6e1a70/960.webp";

    private const string TinyDailyBudget = "0.000001";

    [Theory]
    [InlineData(Page)]
    [InlineData("/robots.txt")]
    [InlineData(Photo)]
    public async Task Ist_das_Tagesbudget_der_App_aufgebraucht_antwortet_jede_Adresse_mit_503_auch_eine_Seite_im_Cache(string path)
    {
        // Arrange
        await using var app = new WebApp();
        app.PublicMediaFile.Answer = _ => new MediaFile(new byte[5000], "image/webp");
        using var browser = Browser(app, ("Egress:DailyBudgetGb", TinyDailyBudget), ("OutputCache:Minutes", "60"));

        // Act
        using var first = await browser.GetAsync(path, TestContext.Current.CancellationToken);
        using var second = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable), (first.StatusCode, second.StatusCode));
    }

    [Theory]
    [InlineData(Page)]
    [InlineData("/robots.txt")]
    [InlineData(Photo)]
    [InlineData("/3d/2687400_1239200-ab12.bin")]
    public async Task Ueber_der_Datenmenge_pro_Client_antwortet_jede_Adresse_mit_429(string path)
    {
        // Arrange
        await using var app = new WebApp();
        app.PublicMediaFile.Answer = _ => new MediaFile(new byte[5000], "image/webp");
        using var browser = Browser(app, ("Egress:ClientBurstMb", "0.0005"), ("Egress:ClientMbPerMinute", "0.000001"));

        // Act
        using var first = await browser.GetAsync(path, TestContext.Current.CancellationToken);
        using var second = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.TooManyRequests), (first.StatusCode, second.StatusCode));
    }

    [Theory]
    [InlineData("/de/gewaesser", "Morgen geht es weiter")]
    [InlineData("/en/waters", "Back tomorrow")]
    [InlineData("/fr/eaux", "De retour demain")]
    [InlineData("/it/acque", "A domani")]
    public async Task Ein_Mensch_liest_die_Absage_in_der_Sprache_der_Seite(string path, string title)
    {
        // Arrange
        await using var app = new WebApp();
        using var browser = Browser(app, ("Egress:DailyBudgetGb", TinyDailyBudget));
        browser.DefaultRequestHeaders.Accept.ParseAdd("text/html");
        using var first = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Act
        using var refused = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains($"<h1>{title}</h1>", await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(Page)]
    [InlineData("/css/base.css")]
    public async Task Auch_Treffer_aus_dem_Output_Cache_und_statische_Dateien_brauchen_das_Tagesbudget_auf(string path)
    {
        // Arrange: Das Budget von 215 KB reicht für 100 Antworten, die nur ihre Header zählen.
        await using var app = new WebApp();
        using var browser = Browser(app, ("Egress:DailyBudgetGb", "0.0002"), ("OutputCache:Minutes", "60"));

        // Act
        var answered = await Until(HttpStatusCode.ServiceUnavailable, browser, path);

        // Assert
        Assert.InRange(answered, 1, 99);
    }

    [Fact]
    public async Task Gezaehlt_wird_nach_der_Kompression_mit_Brotli_bekommt_ein_Client_mehr_Seiten()
    {
        // Arrange
        await using var app = new WebApp();
        using var plain = Browser(app, ("Egress:ClientBurstMb", "0.2"), ("Egress:ClientMbPerMinute", "0.000001"));
        using var compressed = Browser(app, ("Egress:ClientBurstMb", "0.2"), ("Egress:ClientMbPerMinute", "0.000001"));
        compressed.DefaultRequestHeaders.AcceptEncoding.ParseAdd("br");

        // Act
        var pages = (Plain: await Until(HttpStatusCode.TooManyRequests, plain, Page), Compressed: await Until(HttpStatusCode.TooManyRequests, compressed, Page));

        // Assert
        Assert.True(pages.Compressed > pages.Plain, $"{pages}");
    }

    [Fact]
    public async Task Die_Absagen_eines_gesperrten_Clients_nehmen_den_anderen_nichts_weg()
    {
        // Arrange
        await using var app = new WebApp();
        using var blocked = Browser(app, ("Egress:ClientBurstMb", "0.0005"), ("Egress:ClientMbPerMinute", "0.000001"), ("Egress:DailyBudgetGb", "0.0001"), ("Contact:TrustCloudflareHeader", "true"));
        for (var i = 0; i < 150; i++)
        {
            using var refused = await Get(blocked, "/robots.txt", "192.0.2.1");
        }

        // Act
        using var other = await Get(blocked, "/robots.txt", "192.0.2.2");

        // Assert
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Fact]
    public async Task Ein_erfundener_Pfad_unter_health_umgeht_die_Grenze_nicht()
    {
        // Arrange
        await using var app = new WebApp();
        using var browser = Browser(app, ("Egress:DailyBudgetGb", TinyDailyBudget));
        using var page = await browser.GetAsync(Page, TestContext.Current.CancellationToken);

        // Act
        using var response = await browser.GetAsync("/health/x", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Theory]
    [InlineData("/alive")]
    [InlineData("/health/ready")]
    [InlineData("/health/run")]
    public async Task Health_Checks_antworten_auch_ohne_Budget_sonst_startet_App_Service_die_App_neu(string path)
    {
        // Arrange
        await using var app = new WebApp();
        using var browser = Browser(app, ("Egress:DailyBudgetGb", TinyDailyBudget));
        using var page = await browser.GetAsync(Page, TestContext.Current.CancellationToken);

        // Act
        using var health = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Admin, HttpStatusCode.OK)]
    [InlineData(Roles.Contributor, HttpStatusCode.TooManyRequests)]
    public async Task Nur_ein_Admin_kommt_ueber_die_Grenze_denn_registrieren_kann_sich_jeder(string role, HttpStatusCode expected)
    {
        // Arrange
        await using var app = new WebApp();
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("user-1", "Anna", "de", [role]));
        app.MirrorSignIn();
        using var browser = Browser(app, ("Egress:ClientBurstMb", "0.3"), ("Egress:ClientMbPerMinute", "0.000001"));
        using var signIn = await WebApp.Submit(browser, "/de/account/sign-in", "sign-in",
            new Dictionary<string, string> { ["Input.Email"] = "anna@example.org", ["Input.Password"] = "richtiges-passwort" }, TestContext.Current.CancellationToken);
        for (var i = 0; i < 40; i++)
        {
            using var page = await browser.GetAsync(Page, TestContext.Current.CancellationToken);
        }

        // Act
        using var response = await browser.GetAsync(Page, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal((HttpStatusCode.Redirect, expected), (signIn.StatusCode, response.StatusCode));
    }

    [Fact]
    public void Viele_Anfragen_zugleich_bekommen_zusammen_nicht_mehr_als_das_Guthaben_des_Clients()
    {
        // Arrange
        var clock = new Clock(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
        var budget = new ClientByteBudget(Options.Create(new EgressOptions { ClientBurstMb = 1, ClientMbPerMinute = 1 }), clock);

        // Act
        var admitted = Enumerable.Range(0, 100).Count(_ => budget.TryReserve("client"));

        // Assert
        Assert.InRange(admitted, 1, 4);
    }

    [Fact]
    public void Eine_grosse_Datei_muss_der_Client_abwarten_bevor_er_die_naechste_bekommt()
    {
        // Arrange
        var clock = new Clock(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
        var budget = new ClientByteBudget(Options.Create(new EgressOptions { ClientBurstMb = 1, ClientMbPerMinute = 1 }), clock);
        budget.TryReserve("client");
        budget.Settle("client", 3 * 1024 * 1024);
        clock.Now = clock.Now.AddMinutes(1);
        var afterOneMinute = budget.TryReserve("client");
        clock.Now = clock.Now.AddMinutes(2);

        // Act
        var afterThreeMinutes = budget.TryReserve("client");

        // Assert
        Assert.False(afterOneMinute);
        Assert.True(afterThreeMinutes);
    }

    /// <summary>So viele Antworten kommen vor der ersten mit <paramref name="status"/>, höchstens 100.</summary>
    private static async Task<int> Until(HttpStatusCode status, HttpClient browser, string path)
    {
        for (var answered = 0; answered < 100; answered++)
        {
            using var response = await browser.GetAsync(path, TestContext.Current.CancellationToken);
            if (response.StatusCode == status)
            {
                return answered;
            }
        }

        return 100;
    }

    private static async Task<HttpResponseMessage> Get(HttpClient browser, string path, string address)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("CF-Connecting-IP", address);
        return await browser.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static HttpClient Browser(WebApp app, params (string Key, string Value)[] settings) =>
        app.WithWebHostBuilder(host => host.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(settings.ToDictionary(s => s.Key, s => (string?)s.Value))))
            .CreateClient(new() { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
