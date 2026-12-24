using System.Net;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.DiveSites.Queries;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.WaterBodies.Queries;

namespace Tauchplaetze.Web.Tests;

public class DirectoryPageTests : IClassFixture<WebApp>
{
    private readonly WebApp app;

    public DirectoryPageTests(WebApp app)
    {
        this.app = app;
        app.WaterBodyList.Answer = _ => [new WaterBodySummary(1, "zuerichsee", "Zürichsee", WaterBodyType.Lake, 47.26, 8.68, 1), new WaterBodySummary(3, "rhein", "Rhein", WaterBodyType.River, 47.56, 7.59, 0)];
        app.SiteList.Answer = query => query.WaterBodySlug is null or "zuerichsee"
            ? [new DiveSiteListItem("riff-williams-herrliberg", "Riff Williams", "Herrliberg", "zuerichsee", "Zürichsee", WaterBodyType.Lake, 47.2849, 8.6085, 0, 3, 6.5m)]
            : [];
        app.WaterBody.Answer = query => query.Slug == "zuerichsee" ? new WaterBodyDetails(1, "zuerichsee", "Zürichsee", WaterBodyType.Lake, 47.26, 8.68) : null;
        app.Finder.Answer = query => new FoundDiveSites(
            [new FoundDiveSite("riff-williams-herrliberg", "Riff Williams", "Herrliberg", "ZH", "Zürichsee", 47.2849, 8.6085, 6.5m, null, 30, [SiteTrait.Wall], null,
                Symbols: new SiteSymbols(NoticeKind.Closure, null, 30, null, [SiteSymbol.Wall]))],
            31, query.Page, 2, SiteSort.Index,
            [new DiveSiteListItem("riff-williams-herrliberg", "Riff Williams", "Herrliberg", "zuerichsee", "Zürichsee", WaterBodyType.Lake, 47.2849, 8.6085, 0, 3, 6.5m)],
            318, 80, query.WaterBodySlug == "rhein" ? "Rhein" : null);
    }

    [Theory]
    [InlineData("/de/tauchplaetze", "318 Plätze an 80 Gewässern.", "title=\"Steilwand\"", "31 Treffer")]
    [InlineData("/fr/sites-de-plongee", "318 sites dans 80 lacs et rivières.", "title=\"Tombant\"", "31 résultats")]
    public async Task Das_Verzeichnis_zeigt_Suche_Eigenschaften_Treffer_mit_Symbolen_Legende_und_Karte_mit_Gruppen(string path, string count, string wall, string results)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync(path, TestContext.Current.CancellationToken);

        // Assert
        var text = VisibleText.Of(html);
        Assert.Contains(count, text);
        Assert.Contains("Riff Williams", text);
        var hits = html[html.IndexOf("class=\"site-list\"", StringComparison.Ordinal)..];
        Assert.Contains(wall, hits);
        Assert.Contains("data-symbol=\"notice-closure\"", hits);
        Assert.Contains("data-symbol=\"depth\"", hits);
        Assert.Contains("data-symbol-legend", html);
        Assert.Contains(results, text);
        Assert.Contains("type=\"search\" name=\"q\"", html);
        Assert.Contains("data-cluster=\"true\"", html);
    }

    [Fact]
    public async Task Suche_Eigenschaften_Sortierung_und_Seite_kommen_aus_der_URL()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        await browser.GetStringAsync("/de/tauchplaetze?q=zurich&f=wreck&f=cave&f=unbekannt&stroemung=schwach&leben=3&umgebung=4&tiefe=tief&sort=name&page=2", TestContext.Current.CancellationToken);

        // Assert
        var query = app.Finder.LastQuery!;
        Assert.Equal(("zurich", SiteSort.Name, 2), (query.Text, query.Sort, query.Page));
        Assert.Equal([SiteTrait.Wreck, SiteTrait.Cave], query.Traits!.Order());
        Assert.Equal(new RatingFilter(Current: CurrentBand.Weak, MarineLife: 3, Surroundings: 4, Depth: DepthBand.Deeper), query.Ratings);
    }

    [Fact]
    public async Task Alte_Links_mit_Steilwand_und_Einsteiger_als_Eigenschaft_gelten_als_Auswahl()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze?f=wall&f=beginner", TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(app.Finder.LastQuery!.Traits!);
        Assert.Equal(new RatingFilter(DifficultyBand.Beginner, Wall: 3), app.Finder.LastQuery.Ratings);
        Assert.Contains("value=\"einsteiger\" selected", html);
    }

    [Fact]
    public async Task Der_alte_Filter_nach_Gewaesser_gilt_weiter_und_laesst_sich_entfernen()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze?gewaesser=rhein&q=platz", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("rhein", app.Finder.LastQuery!.WaterBodySlug);
        Assert.Contains("Rhein ×", VisibleText.Of(html));
        Assert.Contains("href=\"/de/tauchplaetze?q=platz\"", html);
    }

    [Theory]
    [InlineData("?page=abc&lat=x&lng=1e999&sort=quatsch&f=%3Cb%3E")]
    [InlineData("?page=-3&lat=91&lng=8.5")]
    [InlineData("?page=99999999999999999999&lat=NaN&lng=Infinity")]
    public async Task Unsinnige_Werte_in_der_URL_werden_ignoriert_und_die_Liste_erscheint(string query)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync("/de/tauchplaetze" + query, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Riff Williams", VisibleText.Of(html));
        Assert.Equal((1, (double?)null, (SiteSort?)null), (app.Finder.LastQuery!.Page, app.Finder.LastQuery.Latitude, app.Finder.LastQuery.Sort));
        Assert.Empty(app.Finder.LastQuery.Traits!);
    }

    [Fact]
    public async Task Ein_unbekanntes_Gewaesser_zeigt_keinen_Chip()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze?gewaesser=unbekannt", TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("unbekannt", VisibleText.Of(html));
        Assert.DoesNotContain("name=\"gewaesser\"", html);
    }

    [Fact]
    public async Task Canonical_und_Sprachversionen_kommen_aus_der_Konfiguration_ohne_Suche()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/sites-de-plongee?q=thoune&page=2", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("rel=\"canonical\" href=\"https://tauchplaetze.ch/fr/sites-de-plongee\"", html);
        Assert.Contains("hreflang=\"de\" href=\"https://tauchplaetze.ch/de/tauchplaetze\"", html);
        Assert.Contains("<meta name=\"description\"", html);
    }

    [Fact]
    public async Task Die_Seitenlinks_behalten_die_Suche()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze?q=see&tiefe=20&f=wreck&schwierigkeit=einsteiger&wand=4", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("href=\"/de/tauchplaetze?q=see&amp;f=wreck&amp;schwierigkeit=einsteiger&amp;wand=4&amp;tiefe=20&amp;page=2\"", html);
        Assert.Contains("Seite 1 von 2", VisibleText.Of(html));
    }

    [Fact]
    public async Task Die_Gewaesserseite_zeigt_ihre_Plaetze_und_ein_unbekanntes_Gewaesser_ergibt_404()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/it/acque/zuerichsee", TestContext.Current.CancellationToken);
        using var unknown = await browser.GetAsync("/it/acque/gibt-es-nicht", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("Riff Williams", VisibleText.Of(html));
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Theory]
    [InlineData("?lat=47.38&lng=8.54", "In der Nähe ×")]
    [InlineData("?lat=47.38&lng=8.54&ort=Z%C3%BCrich", "In der Nähe von Zürich ×")]
    public async Task Der_Chip_zum_Standort_nennt_den_Ort_aus_dem_Link_und_nie_den_Standort_des_Lesers(string query, string chip)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync($"/de/tauchplaetze{query}&f=wreck", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(chip, VisibleText.Of(html));
        Assert.DoesNotContain("In deiner Nähe", VisibleText.Of(html));
        Assert.Contains("href=\"/de/tauchplaetze?f=wreck\"", html);
    }

    [Fact]
    public async Task Die_Gewaesserseite_sucht_mit_Filtern_Sortierung_und_Seite_aus_der_URL_und_bietet_ohne_Treffer_alle_Plaetze_an()
    {
        // Arrange
        app.Finder.Answer = query => new FoundDiveSites([], 0, 1, 1, SiteSort.Name, [], 318, 80, "Zürichsee");
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/gewaesser/zuerichsee?f=cave&f=unbekannt&schwierigkeit=einsteiger&leben=9&sort=name&page=2", TestContext.Current.CancellationToken);

        // Assert
        var query = app.Finder.LastQuery!;
        Assert.Equal(("zuerichsee", SiteSort.Name, 2), (query.WaterBodySlug, query.Sort, query.Page));
        Assert.Equal([SiteTrait.Cave], query.Traits!);
        Assert.Equal(new RatingFilter(DifficultyBand.Beginner), query.Ratings);
        Assert.Contains("value=\"cave\" checked", html);
        Assert.Contains("Keine Plätze gefunden.", VisibleText.Of(html));
        Assert.Contains("href=\"/de/gewaesser/zuerichsee\"", html);
    }

    [Fact]
    public async Task Die_Seitenlinks_der_Gewaesserseite_behalten_Filter_und_Sortierung()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/gewaesser/zuerichsee?tiefe=40&sort=name", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("href=\"/de/gewaesser/zuerichsee?tiefe=40&amp;sort=name&amp;page=2\"", html);
        Assert.Contains("Was bedeuten die Symbole?", VisibleText.Of(html));
    }

    [Fact]
    public async Task Die_Gewaesserseite_zeigt_Steckbrief_und_Ausblick_in_der_Sprache_der_Seite()
    {
        // Arrange
        var facts = new WaterBodyFacts("Q14407", 136, 88.66m, Inflows: [new("Linth", "Linth", "Linth", "Linth"), new("Jona", "Jona", "Jona", "Jona"), new("Aabach", "Aabach", "Aabach", "Aabach"), new("Hornbach", "Hornbach", "Hornbach", "Hornbach"), new("Wolfbach", "Wolfbach", "Wolfbach", "Wolfbach")],
            Wikipedia: new Dictionary<string, string> { ["de"] = "Zürichsee", ["fr"] = "Lac de Zurich" });
        app.WaterBody.Answer = query => query.Slug == "zuerichsee"
            ? new WaterBodyDetails(1, "zuerichsee", "lac de Zurich", WaterBodyType.Lake, 47.26, 8.68, new WaterBodyProfile(facts, 406, WaterBodyBottom.Wall | WaterBodyBottom.Mud, "Épaves et tombants."))
            : null;
        app.WaterBodyOutlook.Answer = _ => new WaterBodyOutlook([new OutlookDay(new DateOnly(2026, 10, 17), 5.0m, 3), new OutlookDay(new DateOnly(2026, 10, 19), 6.5m, 2)], OutlookTrend.Better);
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/eaux/zuerichsee", TestContext.Current.CancellationToken);

        // Assert
        var text = VisibleText.Of(html);
        Assert.Contains("136 m", text);
        Assert.Contains("Linth, Jona, Aabach, Hornbach et 1 autre", text);
        Assert.Contains("tombants, vase", text);
        Assert.Contains("Connu pour : Épaves et tombants.", text);
        Assert.Contains("href=\"https://fr.wikipedia.org/wiki/Lac_de_Zurich\"", html);
        Assert.Contains("Plutôt meilleur", text);
        Assert.Contains(6.5m.ToString("0.0", new System.Globalization.CultureInfo("fr-CH")), text);
    }

    [Fact]
    public async Task Nur_ein_See_mit_Modell_hat_den_Sticker_3D()
    {
        // Arrange
        var model = new LakeModel(2723380, 1219120, 30, 513, 100, [new LakeRiver(LakeRiverKind.Inflow, 47.119, 9.3, new LocalizedName("Seez", "Seez", "Seez", "Seez"))]);
        app.WaterBody.Answer = query => new WaterBodyDetails(1, query.Slug, query.Slug, WaterBodyType.Lake, 47.12, 9.2, Model: query.Slug == "walensee" ? model : null);
        using var browser = app.Browser();

        // Act
        var withModel = await browser.GetStringAsync("/de/gewaesser/walensee", TestContext.Current.CancellationToken);
        var without = await browser.GetStringAsync("/de/gewaesser/luganersee", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("data-lake-3d", withModel);
        Assert.Contains("Seez", withModel);
        Assert.DoesNotContain("data-lake-3d", without);
        Assert.Contains("site-map", without);
    }

    [Fact]
    public async Task Die_Navigation_markiert_die_aktuelle_Seite()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/eaux", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("href=\"/fr/eaux\" aria-current=\"page\"", html);
    }
}
