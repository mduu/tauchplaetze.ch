using System.Net;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.Editorial.Queries;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Translations;
using Tauchplaetze.Web.Features.FillingStations;

namespace Tauchplaetze.Web.Tests;

public class EditFillingStationPageTests : IClassFixture<WebApp>
{
    private static readonly FillingStationContent Content = new(
        "Füllstation WZT", FillingStationOperator.Shop, true, FillingStationAccess.MembersOnly, "https://wzt.ch/mitglied", 47.346, 8.5635, "8008", "Zürich", "https://wzt.ch", null, null,
        [new(FillingGas.Air, [new("de", "CHF 8.–"), new("fr", "CHF 8.– la bouteille")]), new(FillingGas.Nitrox, [new("de", "CHF 12.–")])],
        [new StationTexts("de", "Rund um die Uhr", "Mo–Fr 9–18", null, null, null, null)],
        SusvAttributionRemoved: true);

    private readonly WebApp app;

    public EditFillingStationPageTests(WebApp app)
    {
        this.app = app;
        app.SignIn.Answer = _ => new SignInOutcome(SignInStatus.Succeeded, new SignedInAccount("user-1", "Lucie", "fr", [Roles.Contributor]));
        app.StationForEditing.Answer = query => query.Slug == "wzt" ? new FillingStationForEditing(Guid.NewGuid(), "wzt", FillingStationStatus.Published, 3, Content, true) : null;
        app.TranslationAllowance.Answer = _ => new TranslationAllowance(TranslationError.Unavailable, 0);
    }

    [Theory]
    [InlineData("/de/fuellstationen/wzt/bearbeiten")]
    [InlineData("/de/fuellstationen/neu")]
    public async Task Ohne_Anmeldung_fuehren_Bearbeiten_und_Vorschlagen_zur_Anmeldung(string path)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/de/account/sign-in?returnUrl=", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Der_Bearbeiten_Modus_zeigt_Inhalt_und_Preise_der_Sprache_und_eine_unbekannte_Station_gibt_es_nicht()
    {
        // Arrange
        using var browser = app.Browser();
        await SignIn(browser);

        // Act
        var html = WebUtility.HtmlDecode(await browser.GetStringAsync("/fr/stations-de-gonflage/wzt/modifier", TestContext.Current.CancellationToken));
        using var unknown = await browser.GetAsync("/fr/stations-de-gonflage/gibt-es-nicht/modifier", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("value=\"Füllstation WZT\"", html);
        Assert.Contains("value=\"CHF 8.– la bouteille\"", html);
        Assert.Contains("value=\"https://wzt.ch/mitglied\"", html);
        Assert.Contains("noindex", html);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public void Das_Formular_aendert_nichts_ohne_Eingabe_und_laesst_weg_was_es_nicht_mehr_zeigt()
    {
        // Arrange
        var form = StationForm.From(Content);
        var unchanged = form.ToContent();

        // Act
        form.Operator = FillingStationOperator.Club;
        form.Gases.Remove(FillingGas.Nitrox);
        form.WebsiteUrl = "www.wzt.ch";
        var changed = form.ToContent();

        // Assert
        Assert.True(unchanged.SusvAttributionRemoved);
        Assert.Equal("Mo–Fr 9–18", unchanged.Translations.Single(t => t.Culture == "de").ShopHours);
        Assert.Equal(["CHF 8.–", "CHF 12.–"], unchanged.Gases.Select(g => g.Prices.Single(p => p.Culture == "de").Text));
        Assert.All(changed.Translations, t => Assert.Null(t.ShopHours));
        Assert.Equal([FillingGas.Air], changed.Gases.Select(g => g.Gas));
        Assert.Equal("https://www.wzt.ch", changed.WebsiteUrl);
    }

    [Fact]
    public void Ein_halbes_Zeitfenster_und_eine_Ausnahme_ohne_Tag_gehen_nicht_still_verloren()
    {
        // Arrange
        var form = StationForm.From(Content);
        form.FillingPlan.Week[DayOfWeek.Monday].AddRange([new WindowForm { From = new(9, 0) }, new WindowForm()]);
        form.FillingPlan.Exceptions.Add(new HoursExceptionForm());

        // Act
        var plan = form.ToContent().FillingPlan!;

        // Assert
        var window = Assert.Single(plan.Week.Single().Windows);
        Assert.True(window.To < window.From);
        Assert.True(plan.Exceptions.Single().Until < plan.Exceptions.Single().From);
    }

    [Fact]
    public void Montag_laesst_sich_bis_Freitag_uebernehmen_und_ein_Club_hat_keine_Zeiten_des_Shops()
    {
        // Arrange
        var hours = new OpeningHours(false, [new(DayOfWeek.Monday, [new(new(9, 0), new(12, 0))]), new(DayOfWeek.Saturday, [new(new(8, 0), new(10, 0))])], []);
        var form = StationForm.From(Content with { FillingPlan = hours, ShopPlan = hours });

        // Act
        form.FillingPlan.CopyMondayToFriday();
        form.Operator = FillingStationOperator.Club;
        var content = form.ToContent();

        // Assert
        Assert.Equal([9, 9, 9, 9, 9, 8], content.FillingPlan!.Week.Select(d => d.Windows.Single().From.Hour));
        Assert.Null(content.ShopPlan);
    }

    private static async Task SignIn(HttpClient browser)
    {
        using var response = await WebApp.Submit(browser, "/fr/account/sign-in", "sign-in", new() { ["Input.Email"] = "lucie@example.org", ["Input.Password"] = "x" }, TestContext.Current.CancellationToken);
    }
}
