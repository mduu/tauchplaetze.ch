using Tauchplaetze.Core.Features.Media;
using System.Net;
using System.Text.RegularExpressions;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.Shipping.Queries;
using Tauchplaetze.Core.Features.Shipping;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Web.Tests;

public class DiveSitePageTests : IClassFixture<WebApp>
{
    private const string Slug = "riff-williams-herrliberg";

    private const string WithForecast = "platz-mit-prognose";

    private static readonly Guid ForecastSiteId = Guid.NewGuid();

    private const string River = "strandbad-rheinfelden";

    private const string WithTexts = "terlinden-kuesnacht-zh";

    private const string WithSusv = "strick-arth";

    private static readonly Guid SusvSiteId = Guid.NewGuid();

    private const string WithoutPhoto = "platz-ohne-foto";

    private static readonly Guid WithoutPhotoId = Guid.NewGuid();

    private static readonly Guid RiverSiteId = Guid.NewGuid();

    private readonly WebApp app;

    private static readonly Guid HeroPhotoId = Guid.NewGuid();

    private static PublicPhoto Photo(Guid id, MediaSection section, string? caption, string altText) =>
        new(id, section, null, 960, 640, 18, "Anna Muster", null, caption, altText,
            [new MediaRendition(480, $"https://media.test/{(id == HeroPhotoId ? "hero" : id)}/480.webp"), new MediaRendition(960, $"https://media.test/{(id == HeroPhotoId ? "hero" : id)}/960.webp")]);

    public DiveSitePageTests(WebApp app)
    {
        this.app = app;
        app.DiveSites.Add(Slug, new DiveSiteLookup.Found(new DiveSiteDetails(
            Guid.NewGuid(), Slug, "Riff Williams", "zuerichsee", "Zürichsee", WaterBodyType.Lake, "Herrliberg", "ZH", 47.2849, 8.6085, 0, DateTimeOffset.UtcNow, [], [], OtherNames: ["Grosser Parkplatz", "Seeterrasse"],
            Terrain: new SiteTerrainGrid("2687400_1239200-ab12.bin", 2687400, 1239200, 201, 2))));
        app.DiveSites.Add(WithForecast, new DiveSiteLookup.Found(new DiveSiteDetails(
            ForecastSiteId, WithForecast, "Platz mit Prognose", "zuerichsee", "Zürichsee", WaterBodyType.Lake, "Herrliberg", "ZH", 47.28, 8.6, 0, DateTimeOffset.UtcNow,
            [new SiteNotice(NoticeKind.Closure, "Tauchplatz gesperrt wegen Bauarbeiten.", new DateOnly(2027, 4, 1), true), new SiteNotice(NoticeKind.Info, "Parking payant.", null, false)],
            [new SiteEntryPoint(EntryPointKind.EntryAndExit, 47.2851, 8.6081, "Treppe beim Bootshaus")],
            new SiteRatings(3, 5, null, null, 1, null),
            [new SiteSketchFeature(SketchKind.Sculpture, [new SitePoint(47.2852, 8.6080)], 12, "Madonna")],
            [Photo(HeroPhotoId, MediaSection.Underwater, "Hecht an der Felswand", "Ein Hecht vor der Felswand"), Photo(Guid.NewGuid(), MediaSection.Surroundings, null, "Steg im Abendlicht")],
            HeroPhotoId)));
        app.Forecasts.Add(ForecastSiteId, new SiteForecast(
            [Day(18, 8.4m, [ReasonCode.ClearBelowThermocline, ReasonCode.CalmLake]) with { CurrentSpeed = 0.023m, CurrentDirection = 45, CurrentLevel = CurrentLevel.Calm }, Day(19, 6.2m, [ReasonCode.Windy]), Day(20, null, [])],
            DateTimeOffset.UtcNow,
            Hours(new DateTime(2030, 1, 7))));
        app.DiveSites.Add(WithoutPhoto, new DiveSiteLookup.Found(new DiveSiteDetails(
            WithoutPhotoId, WithoutPhoto, "Platz ohne Foto", "zuerichsee", "Zürichsee", WaterBodyType.Lake, "Herrliberg", "ZH", 47.28, 8.6, 0, DateTimeOffset.UtcNow, [], [])));
        app.Forecasts.Add(WithoutPhotoId, new SiteForecast([Day(18, 8.4m, [ReasonCode.CalmLake]) with { ThermoclineTop = 15m, ThermoclineBottom = 30m }], DateTimeOffset.UtcNow, Hours(new DateTime(2030, 1, 7))));
        app.DiveSites.Add(River, new DiveSiteLookup.Found(new DiveSiteDetails(
            RiverSiteId, River, "Strandbad", "rhein", "Rhein", WaterBodyType.River, "Rheinfelden", "AG", 47.55164, 7.7767, 0, DateTimeOffset.UtcNow, [], [])));
        app.Discharge.Answer = query => query.DiveSiteId == RiverSiteId ? RiverDischarge() : null;
        app.Forecasts.Add(RiverSiteId, new SiteForecast(
            [Day(18, 7.2m, [ReasonCode.Windy]) with { ProfileSource = ProfileSource.RiverStation, TemperatureAt10m = null, TemperatureAt20m = null, TemperatureAt30m = null, ThermoclineTop = null, ThermoclineBottom = null, SecchiDepth = null, SecchiObservedAt = null }],
            DateTimeOffset.UtcNow, Hours(new DateTime(2030, 1, 7)), WaterBodyType.River));
        app.DiveSites.Add(WithTexts, new DiveSiteLookup.Found(new DiveSiteDetails(
            Guid.NewGuid(), WithTexts, "Terlinden", "zuerichsee", "Zürichsee", WaterBodyType.Lake, "Küsnacht", "ZH", 47.31, 8.58, 0, DateTimeOffset.UtcNow, [], [],
            new SiteRatings(4, 5, null, null, null, null),
            Texts: new SiteTexts(
                new SiteText("Steilwand bis **40 m**.\n\n- Felsen\n- Hechte <script>alert(1)</script>", false, false),
                new SiteText("Schöner Uferweg.", false, false),
                new SiteText("Parkplatz an der Seestrasse.", true, false),
                new SiteText("Schiffsverkehr beachten.", false, true),
                new SiteText("Restaurant Sonne am Hafen.", false, false),
                new SiteText("Im Hafen ist Tauchen verboten.", false, false)),
            HasDivingBan: true)));
        app.DiveSites.Add(WithSusv, new DiveSiteLookup.Found(new DiveSiteDetails(
            SusvSiteId, WithSusv, "Strick", "zugersee", "Zugersee", WaterBodyType.Lake, "Arth", "SZ", 47.066, 8.524, 0, DateTimeOffset.UtcNow,
            [
                new SiteNotice(NoticeKind.Closure, "Vom 15. Oktober bis 15. Dezember ist das Tauchen untersagt.", new DateOnly(2026, 12, 15), false, NoticeTiming.Today, new DateOnly(2026, 10, 15), true,
                    new SiteNoticeSusv("Arth, Tauchplatz Strick", "https://susv.ch/de/arth-tauchplatz-strick/")),
                new SiteNotice(NoticeKind.Warning, "Bauarbeiten am Einstieg.", new DateOnly(2026, 11, 10), false, NoticeTiming.Soon, new DateOnly(2026, 11, 1)),
                new SiteNotice(NoticeKind.Closure, "Laichzeit der Felchen.", new DateOnly(2027, 1, 31), false, NoticeTiming.Later, new DateOnly(2027, 1, 5), true,
                    new SiteNoticeSusv("Laichschutz", "https://susv.ch/de/laichschutz/")),
            ],
            [],
            ClosedDays: [new DateOnly(2026, 10, 18), new DateOnly(2026, 10, 19)],
            SusvProjects:
            [
                new SiteSusvProject(SusvTopic.Defibrillator, "https://susv.ch/de/defi/"),
                new SiteSusvProject(SusvTopic.MobileToilet, "https://susv.ch/de/wc/"),
                new SiteSusvProject(SusvTopic.SupportProject, "https://susv.ch/de/projekt/"),
                new SiteSusvProject(SusvTopic.InclusiveSite, "https://susv.ch/de/inklusion/"),
            ],
            Symbols: new SiteSymbols(null, DifficultyBand.Advanced, 40, 1200, [SiteSymbol.Defibrillator, SiteSymbol.Inclusive, SiteSymbol.MountainLake]))));
        app.Forecasts.Add(SusvSiteId, new SiteForecast([Day(18, 8.4m, [ReasonCode.CalmLake]), Day(19, 6.2m, [ReasonCode.Windy])], DateTimeOffset.UtcNow, Hours(new DateTime(2030, 1, 7))));
        app.DiveSites.Add("alter-name", new DiveSiteLookup.Moved(Slug));
        app.DiveSites.Add("archiviert", new DiveSiteLookup.Gone());
    }

    [Fact]
    public async Task Eine_Sperrung_des_SUSV_steht_im_Banner_mit_Link_bald_Beginnendes_schmal_Spaeteres_klein_in_der_Lage_und_gesperrte_Tage_in_der_Prognose()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithSusv, TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Contains("href=\"https://susv.ch/de/arth-tauchplatz-strick/\" target=\"_blank\"", html);
        Assert.Contains("Arth, Tauchplatz Strick", text);
        Assert.Contains("bis 15.12.2026", text);
        Assert.Contains("01.11.2026 bis 10.11.2026", text);
        Assert.Contains("jedes Jahr 05.01.–31.01.", text);
        Assert.Contains("data-notice-timing=\"soon\"", html);
        Assert.Contains("data-later-notices", html);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(html, "class=\"day-closed\"").Count);
    }

    [Fact]
    public async Task Projekte_des_SUSV_stehen_als_Eigenschaften_in_der_Kachel_des_Platzes_Defibrillator_und_Toilette_zusaetzlich_an_ihrer_Stelle()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/sites-de-plongee/" + WithSusv, TestContext.Current.CancellationToken);

        // Assert
        var footer = html[html.IndexOf("data-ratings-footer", StringComparison.Ordinal)..];
        footer = footer[..footer.IndexOf("</ul>", StringComparison.Ordinal)];
        var footerText = VisibleText.Of(footer);
        Assert.Contains("Informations de la FSSS", footerText);
        Assert.Contains("Défibrillateur (DAE)", footerText);
        Assert.Contains("Toilettes mobiles", footerText);
        Assert.Contains("Site amélioré", footerText);
        Assert.Contains("Site inclusif", footerText);
        Assert.Contains("href=\"https://susv.ch/de/wc/\"", footer);
        var hero = html[..html.IndexOf("id=\"conditions\"", StringComparison.Ordinal)];
        Assert.Contains("data-symbol=\"inclusive\"", hero);
        Assert.Contains("Lac de montagne · 1200 m", VisibleText.Of(hero));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(html, "data-susv-topic=\"Defibrillator\"").Count);
        Assert.Contains("Toilettes mobiles sur le site", VisibleText.Of(html));
        Assert.Contains("data-text=\"facilities\"", html);
    }

    [Fact]
    public async Task Nahe_an_einer_Landungsstelle_nennt_die_Zeile_unter_der_Karte_die_Station_und_verlinkt_die_Regeln()
    {
        // Arrange
        app.Shipping.Answer = query => query.DiveSiteId == SusvSiteId
            ? new SiteShipping([new SiteShippingFeature(ShippingFeatureKind.LandingStage, "Arth (See)", [[new SitePoint(47.066, 8.525)]], null)], "Arth (See)")
            : SiteShipping.None;
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithSusv, TestContext.Current.CancellationToken);
        var other = await browser.GetStringAsync("/de/tauchplaetze/" + Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("weniger als 100 m von der Schiffstation Arth (See)", VisibleText.Of(html));
        Assert.Contains("href=\"/de/schifffahrt\"", html);
        Assert.Contains("LandingStage", html);
        Assert.DoesNotContain("data-shipping-note", other);
    }

    [Fact]
    public async Task Ein_Platz_mit_Hoehenraster_hat_den_Sticker_3D_ein_Platz_ohne_nicht()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var lake = await browser.GetStringAsync("/de/tauchplaetze/" + Slug, TestContext.Current.CancellationToken);
        var river = await browser.GetStringAsync("/de/tauchplaetze/" + River, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("data-3d-stage", lake);
        Assert.Contains("data-terrain=\"/3d/2687400_1239200-ab12.bin\"", lake);
        Assert.Contains("Riff Williams in 3D ansehen", lake);
        Assert.DoesNotContain("data-3d-stage", river);
    }

    [Theory]
    [InlineData("/de/tauchplaetze/", "Dieser Platz ist erst im Verzeichnis.")]
    [InlineData("/en/dive-sites/", "This site is only in the directory so far.")]
    [InlineData("/fr/sites-de-plongee/", "Ce site ne figure pour l'instant que dans l'annuaire.")]
    [InlineData("/it/siti-di-immersione/", "Per ora questo sito è solo nell'elenco.")]
    public async Task Die_Platzseite_zeigt_Name_Gewaesser_und_Gemeinde_unter_dem_Pfad_jeder_Sprache(string path, string directoryOnly)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var text = VisibleText.Of(await browser.GetStringAsync(path + Slug, TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("Riff Williams", text);
        Assert.Contains("Herrliberg ZH", text);
        Assert.Contains(directoryOnly, text);
    }

    [Fact]
    public async Task Die_Texte_erscheinen_in_ihren_Abschnitten_Restaurants_und_Toiletten_rechts_unter_Umgebung_ohne_Hinweis_erst_im_Verzeichnis()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/sites-de-plongee/" + WithTexts, TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Contains("<strong>40 m</strong>", html);
        Assert.Contains("<li>Felsen</li>", html);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("Parkplatz an der Seestrasse.", text);
        Assert.Contains("Ce texte n'est disponible qu'en allemand.", text);
        Assert.Contains("Traduit automatiquement.", text);
        Assert.Contains("Interdiction de plonger", text);
        Assert.Contains("Im Hafen ist Tauchen verboten.", text);
        Assert.Equal(
            ["Schiffsverkehr", "Uferweg", "Restaurant Sonne", "Parkplatz"],
            new[] { "Schiffsverkehr", "Uferweg", "Restaurant Sonne", "Parkplatz" }.OrderBy(t => text.IndexOf(t, StringComparison.Ordinal)));
        Assert.Matches("class=\"site-details-side\"[\\s\\S]*Restaurant Sonne[\\s\\S]*id=\"practical\"", html);
        Assert.DoesNotContain("data-content-level=\"0\"", html);
    }

    [Fact]
    public async Task Der_Notfall_nennt_Sanitaet_Rega_und_Polizei_zum_Antippen_und_die_Rega_als_Hotline_fuer_Tauchunfaelle()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/it/siti-di-immersione/" + Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("href=\"tel:144\"", html);
        Assert.Contains("href=\"tel:1414\"", html);
        Assert.Contains("href=\"tel:117\"", html);
        Assert.Contains("«incidente subacqueo»", VisibleText.Of(html));
        Assert.Contains("Scheda%20informativa_Trattamento%20degli%20incidenti%20subacquei", html);
    }

    [Fact]
    public async Task Der_Link_zum_Bearbeiten_laedt_die_ganze_Seite_weil_der_Bearbeiten_Modus_interaktiv_ist()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains($"<a href=\"/de/tauchplaetze/{Slug}/bearbeiten\" rel=\"nofollow\" data-enhance-nav=\"false\"", html);
    }

    [Theory]
    [InlineData("/de/tauchplaetze/" + Slug, "/de/account/", "/versionen", "/bearbeiten", "/melden")]
    [InlineData("/it/siti-di-immersione/" + Slug, "/it/account/", "/versioni", "/modifica", "/segnala")]
    public async Task Links_auf_Seiten_die_robots_txt_sperrt_tragen_nofollow(string path, params string[] blocked)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync(path, TestContext.Current.CancellationToken);

        // Assert
        var links = Regex.Matches(html, "<a [^>]*href=\"([^\"]*)\"[^>]*>").Where(m => blocked.Any(b => m.Groups[1].Value.Contains(b, StringComparison.Ordinal))).ToList();
        Assert.Contains(links, m => m.Groups[1].Value.Contains("/account/", StringComparison.Ordinal));
        Assert.Contains(links, m => m.Groups[1].Value.EndsWith(blocked[1], StringComparison.Ordinal));
        Assert.All(links, m => Assert.Contains("rel=\"nofollow\"", m.Value));
    }

    [Fact]
    public async Task Weitere_Namen_stehen_unter_dem_Namen_des_Platzes()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var text = VisibleText.Of(await browser.GetStringAsync("/fr/sites-de-plongee/" + Slug, TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("Riff Williams aussi appelé Grosser Parkplatz, Seeterrasse", text);
    }

    [Fact]
    public async Task Hinweise_stehen_vor_der_Prognose_mit_Art_Enddatum_und_deutschem_Text_als_Ersatz()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/sites-de-plongee/" + WithForecast, TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Contains("Fermé · jusqu'au 01.04.2027", text);
        Assert.Matches("lang=\"de\"[^>]*>Tauchplatz gesperrt wegen Bauarbeiten.", html);
        Assert.True(html.IndexOf("data-notice-kind=\"closure\"", StringComparison.Ordinal) < html.IndexOf("id=\"conditions\"", StringComparison.Ordinal));
        Assert.Contains("Parking payant.", text);
    }

    [Theory]
    [InlineData("/de/tauchplaetze/", "Seepegel sehr tief", "Der See steht auf 405.55 m ü. M., 37 cm unter dem üblichen Stand für diese Jahreszeit.")]
    [InlineData("/en/dive-sites/", "Lake level very low", "The lake is at 405.55 m above sea level, 37 cm below the usual level for this time of year.")]
    [InlineData("/fr/sites-de-plongee/", "Niveau du lac très bas", "Le lac est à 405.55 m d’altitude, 37 cm sous son niveau habituel pour la saison.")]
    [InlineData("/it/siti-di-immersione/", "Livello del lago molto basso", "Il lago è a 405.55 m s.l.m., 37 cm sotto il livello abituale per questo periodo.")]
    public async Task Bei_sehr_tiefem_Seepegel_steht_ein_Hinweis_mit_Pegel_und_Abstand_in_cm_im_ueblichen_Bereich_keiner(string path, string title, string sentence)
    {
        // Arrange
        using var browser = app.Browser();
        var answer = app.LakeLevel.Answer;
        var level = new SiteLakeLevel("2209", "Zürichsee – Zürich", 405.55m, DateTimeOffset.UtcNow, LakeLevelDeviation.VeryLow, -0.374m);

        // Act
        app.LakeLevel.Answer = _ => level;
        var low = VisibleText.Of(await browser.GetStringAsync(path + Slug, TestContext.Current.CancellationToken));
        app.LakeLevel.Answer = _ => level with { Deviation = null };
        var usual = await browser.GetStringAsync(path + Slug, TestContext.Current.CancellationToken);

        // Assert
        app.LakeLevel.Answer = answer;
        Assert.Contains(title, low);
        Assert.Matches(Regex.Escape(sentence).Replace(@"405\.55", "405[.,]55", StringComparison.Ordinal), low);
        Assert.Contains("Zürichsee – Zürich", low);
        Assert.DoesNotContain("data-lake-level", usual);
    }

    [Theory]
    [InlineData(-0.14, "−14 cm", "Seepegel 405.78 m ü. M. · 14 cm unter üblich")]
    [InlineData(0.21, "+21 cm", "Seepegel 405.78 m ü. M. · 21 cm über üblich")]
    [InlineData(0.004, "üblich", "Seepegel 405.78 m ü. M. · wie üblich")]
    public async Task Die_Kachel_Stroemung_zeigt_den_Seepegel_mit_Abstand_zum_ueblichen_Stand_auch_ohne_Hinweis(double fromMedian, string shown, string label)
    {
        // Arrange
        using var browser = app.Browser();
        var answer = app.LakeLevel.Answer;
        app.LakeLevel.Answer = _ => new SiteLakeLevel("2209", "Zürichsee – Zürich", 405.78m, DateTimeOffset.UtcNow, null, (decimal)fromMedian);

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithForecast, TestContext.Current.CancellationToken);

        // Assert
        app.LakeLevel.Answer = answer;
        var text = VisibleText.Of(html);
        Assert.Contains("Strömung und Pegel", text);
        Assert.Contains("405.78 m ü. M.", text);
        Assert.Contains(shown, text);
        Assert.Contains($"aria-label=\"{label}\"", System.Net.WebUtility.HtmlDecode(html));
        Assert.DoesNotContain("data-lake-level=", html);
    }

    [Fact]
    public async Task Mit_Einstiegen_zeigt_die_Karte_die_Einstiege_statt_des_Platzpunkts()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/it/siti-di-immersione/" + WithForecast, TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Contains("Posizione e punti d'entrata", text);
        Assert.Contains("Entrata e uscita Treppe beim Bootshaus", text);
        Assert.Contains("47.2851", html);
        Assert.DoesNotContain("data-here=", html);
    }

    [Fact]
    public async Task Fotos_erscheinen_nach_Abschnitt_mit_Alternativtext_und_Fotograf_das_Titelbild_im_Hero()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithForecast, TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Contains("Unter Wasser", text);
        Assert.Contains("Über Wasser", text);
        Assert.Contains("Foto: Anna Muster · auf 18 m", text);
        Assert.Contains("Titelbild: Anna Muster", text);
        Assert.Contains("alt=\"Ein Hecht vor der Felswand\"", html);
        Assert.Contains("https://media.test/hero/480.webp 480w, https://media.test/hero/960.webp 960w", html);
    }

    [Fact]
    public async Task Die_Bedingungen_zeigen_die_Kacheln_vor_dem_Profil_die_Karte_danach_und_verlinken_die_Quellen()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/sites-de-plongee/" + WithForecast, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(html.IndexOf("class=\"tiles\"", StringComparison.Ordinal) < html.IndexOf("class=\"card profile\"", StringComparison.Ordinal));
        Assert.True(html.IndexOf("class=\"sources\"", StringComparison.Ordinal) < html.IndexOf("id=\"location\"", StringComparison.Ordinal));
        Assert.Matches("href=\"https://www.meteosuisse.admin.ch\"[^>]*>MétéoSuisse</a>", html);
        Assert.Contains("href=\"https://open-meteo.com\"", html);
        Assert.Contains("href=\"https://www.alplakes.eawag.ch\"", html);
        Assert.Contains("href=\"https://www.hydrodaten.admin.ch/fr\"", html);
        Assert.Matches(@"Données : Eawag Alplakes\s*,\s*MétéoSuisse et DWD via Open-Meteo\s*,\s*OFEV\s*\.", VisibleText.Of(html));
        Assert.Single(Regex.Matches(html, "href=\"https://open-meteo.com\""));
    }

    [Fact]
    public async Task Mit_Skizze_traegt_die_Karte_die_Skizze_und_den_Hinweis_dass_sie_nicht_zur_Navigation_dient()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var withSketch = await browser.GetStringAsync("/fr/sites-de-plongee/" + WithForecast, TestContext.Current.CancellationToken);
        var withoutSketch = await browser.GetStringAsync("/fr/sites-de-plongee/" + Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("Croquis, pas pour la navigation.", VisibleText.Of(withSketch));
        Assert.Contains("Madonna", withSketch);
        Assert.DoesNotContain("Croquis, pas pour la navigation.", VisibleText.Of(withoutSketch));
    }

    [Fact]
    public async Task Ohne_Einstiege_zeigt_die_Karte_den_Platz_selbst()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("data-here=", html);
        Assert.Contains("Lage", VisibleText.Of(html));
    }

    [Fact]
    public async Task Bewertete_Skalen_erscheinen_mit_Zahl_Kurztext_und_Erlaeuterung_unbewertete_fehlen()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var text = VisibleText.Of(await browser.GetStringAsync("/fr/sites-de-plongee/" + WithForecast, TestContext.Current.CancellationToken));
        var unrated = await browser.GetStringAsync("/fr/sites-de-plongee/" + Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("3 moyen", text);
        Assert.Contains("5 tombant", text);
        Assert.Contains("1 aucun", text);
        Assert.Contains("L'entrée ou la profondeur demande de l'expérience. Orientation nécessaire.", text);
        Assert.DoesNotContain("Vie aquatique", text);
        Assert.DoesNotContain("data-rating=", unrated);
    }

    [Fact]
    public async Task Die_Routenlinks_fuehren_mit_Dezimalpunkt_zum_Platz_auch_auf_Franzoesisch()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/sites-de-plongee/" + Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("https://www.google.com/maps/dir/?api=1&amp;destination=47.28490,8.60850", html);
        Assert.Contains("https://maps.apple.com/?daddr=47.28490,8.60850&amp;dirflg=d", html);
    }

    [Theory]
    [InlineData("/de/tauchplaetze/", "Ein guter Tag.", "Gut", "Ausblick")]
    [InlineData("/fr/sites-de-plongee/", "Une bonne journée.", "Bonne", "Tendance")]
    public async Task Mit_Prognose_zeigt_die_Seite_Index_Kacheln_und_Tage_mit_Ausblick(string path, string headline, string visibility, string outlook)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync(path + WithForecast, TestContext.Current.CancellationToken);

        // Assert
        var text = VisibleText.Of(html);
        Assert.Contains(headline, text);
        Assert.Contains(visibility, text);
        Assert.Contains(outlook, text);
        Assert.Contains("data-index-band=\"high\"", html);
        Assert.Contains("data-outlook=\"true\"", html);
    }

    [Fact]
    public async Task Das_Wetter_pro_Stunde_erscheint_mit_einer_Zusammenfassung_pro_Tag()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithForecast, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("Wetterverlauf", VisibleText.Of(html));
        Assert.Matches(@"<desc[^>]*>Mo 07\.01\.: 8 bis 14 °C, 2[.,]0 mm Regen, Wind bis 15 km/h\.", WebUtility.HtmlDecode(html));
        Assert.Contains("href=\"#wx-rain\"", html);
    }

    [Fact]
    public async Task Der_Pfad_einer_anderen_Sprache_ergibt_404()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync($"/en/tauchplaetze/{Slug}", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Ein_alter_Slug_leitet_dauerhaft_auf_den_aktuellen_in_derselben_Sprache_weiter()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync("/fr/sites-de-plongee/alter-name", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal($"/fr/sites-de-plongee/{Slug}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Ein_archivierter_Platz_ergibt_410()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync("/de/tauchplaetze/archiviert", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
    }

    [Fact]
    public async Task Der_Sprachwechsel_fuehrt_auf_denselben_Platz_mit_uebersetztem_Pfad()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync($"/de/tauchplaetze/{Slug}", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains($"href=\"/it/siti-di-immersione/{Slug}\"", html);
        Assert.Contains($"hreflang=\"en\" href=\"https://tauchplaetze.ch/en/dive-sites/{Slug}\"", html);
    }

    [Theory]
    [InlineData("?km=25")]
    [InlineData("?v=3&x=1")]
    public async Task Das_Canonical_zeigt_auf_die_Adresse_ohne_Query_auf_der_Hauptdomain(string query)
    {
        // Arrange
        using var browser = app.Browser();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/de/tauchplaetze/{Slug}{query}");
        request.Headers.Host = "app-tauchplaetze-prod.azurewebsites.net";

        // Act
        using var response = await browser.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "rel=\"canonical\""));
        Assert.Contains($"<link rel=\"canonical\" href=\"https://tauchplaetze.ch/de/tauchplaetze/{Slug}\"", html);
    }

    [Fact]
    public async Task Die_Startseite_einer_Sprache_ist_ihr_eigenes_Canonical()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("<link rel=\"canonical\" href=\"https://tauchplaetze.ch/fr\"", html);
    }

    [Fact]
    public async Task Ein_Platz_mit_Prognose_nennt_Ort_Index_und_Sprungschicht_in_Titel_Beschreibung_und_Vorschau()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = WebUtility.HtmlDecode(await browser.GetStringAsync($"/de/tauchplaetze/{WithoutPhoto}", TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("<title>Platz ohne Foto – Tauchplatz Zürichsee · tauchplaetze.ch</title>", html);
        Assert.Contains("<meta name=\"description\" content=\"Tauchplatz Platz ohne Foto, Herrliberg ZH, Zürichsee. Heute: Tauch-Index 8.4/10", html);
        Assert.Contains("Sprungschicht 15–30 m.", html);
        Assert.Contains("<meta property=\"og:title\" content=\"Platz ohne Foto – Tauchplatz Zürichsee\"", html);
        Assert.Contains("<meta property=\"og:type\" content=\"article\"", html);
        Assert.Contains($"<meta property=\"og:url\" content=\"https://tauchplaetze.ch/de/tauchplaetze/{WithoutPhoto}\"", html);
        Assert.Contains("<meta property=\"og:locale\" content=\"de_CH\"", html);
        Assert.Matches("<meta property=\"og:image\" content=\"https://tauchplaetze.ch/img/og-default[^\"]*\\.png\"", html);
        Assert.Contains("<meta name=\"twitter:card\" content=\"summary_large_image\"", html);
    }

    [Fact]
    public async Task Die_Vorschau_eines_Platzes_mit_Titelbild_zeigt_das_Titelbild_in_der_Sprache_der_Seite()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = WebUtility.HtmlDecode(await browser.GetStringAsync($"/fr/sites-de-plongee/{WithForecast}", TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("<meta property=\"og:image\" content=\"https://media.test/hero/960.webp\"", html);
        Assert.Contains("<meta property=\"og:image:alt\" content=\"Ein Hecht vor der Felswand\"", html);
        Assert.Contains("<meta property=\"og:locale\" content=\"fr_CH\"", html);
        Assert.Contains("<meta property=\"og:locale:alternate\" content=\"de_CH\"", html);
        Assert.Contains($"Site de plongée Platz mit Prognose, Herrliberg ZH, Zürichsee. Aujourd'hui : indice de plongée {French(8.4m)}/10", html);
    }

    [Fact]
    public async Task Ein_Platz_ohne_Prognose_beschreibt_Ort_und_Angebot_ohne_Werte()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = WebUtility.HtmlDecode(await browser.GetStringAsync($"/it/siti-di-immersione/{Slug}", TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("<meta name=\"description\" content=\"Sito d'immersione Riff Williams, Herrliberg ZH, Zürichsee. Previsione d'immersione giornaliera, mappa e punti d'entrata.\"", html);
        Assert.DoesNotContain("Oggi:", html);
    }

    [Fact]
    public async Task Ein_Platz_beschreibt_sich_als_Sehenswuerdigkeit_mit_Koordinaten_Ort_Gewaesser_und_Brotkrumen()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync($"/fr/sites-de-plongee/{WithForecast}", TestContext.Current.CancellationToken);

        // Assert
        var graph = JsonLdGraph(html);
        var place = graph.Single(n => n.GetProperty("@type").GetString() == "TouristAttraction");
        Assert.Equal("Platz mit Prognose", place.GetProperty("name").GetString());
        Assert.Equal(47.28, place.GetProperty("geo").GetProperty("latitude").GetDouble());
        Assert.Equal("Herrliberg", place.GetProperty("address").GetProperty("addressLocality").GetString());
        Assert.Equal("CH", place.GetProperty("address").GetProperty("addressCountry").GetString());
        Assert.Equal("LakeBodyOfWater", place.GetProperty("containedInPlace").GetProperty("@type").GetString());
        Assert.Equal("https://tauchplaetze.ch/fr/eaux/zuerichsee", place.GetProperty("containedInPlace").GetProperty("url").GetString());
        Assert.Equal("https://media.test/hero/960.webp", place.GetProperty("image").GetString());
        var crumbs = graph.Single(n => n.GetProperty("@type").GetString() == "BreadcrumbList").GetProperty("itemListElement").EnumerateArray().Select(i => i.GetProperty("name").GetString()).ToList();
        Assert.Equal(["tauchplaetze.ch", "Zürichsee", "Platz mit Prognose"], crumbs);
    }

    [Fact]
    public async Task Ein_Name_mit_Script_Tag_bricht_nicht_aus_den_strukturierten_Daten_aus()
    {
        // Arrange
        app.DiveSites.Add("boese", new DiveSiteLookup.Found(new DiveSiteDetails(
            Guid.NewGuid(), "boese", "Platz </script><script>alert(1)</script>", "zuerichsee", "Zürichsee", WaterBodyType.Lake, null, null, 47.28, 8.6, 0, DateTimeOffset.UtcNow, [], [])));
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/boese", TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("<script>alert(1)", html);
        Assert.Equal("Platz </script><script>alert(1)</script>", JsonLdGraph(html).Single(n => n.GetProperty("@type").GetString() == "TouristAttraction").GetProperty("name").GetString());
    }

    [Fact]
    public async Task Ist_die_Prognose_fuer_die_Beschreibung_zu_lang_kuerzt_sie_die_Werte_statt_sie_wegzulassen()
    {
        // Arrange
        var id = Guid.NewGuid();
        app.DiveSites.Add("langer-name", new DiveSiteLookup.Found(new DiveSiteDetails(
            id, "langer-name", "Unterwasserpark beim alten Bootshaus", "zuerichsee", "lac de Zurich", WaterBodyType.Lake, "Herrliberg", "ZH", 47.28, 8.6, 0, DateTimeOffset.UtcNow, [], [])));
        app.Forecasts.Add(id, new SiteForecast([Day(18, 8.4m, [ReasonCode.CalmLake]) with { SecchiDepthShore = 4.5m, ThermoclineTop = 18.5m, ThermoclineBottom = 24.5m }], DateTimeOffset.UtcNow, Hours(new DateTime(2030, 1, 7))));
        using var browser = app.Browser();

        // Act
        var html = WebUtility.HtmlDecode(await browser.GetStringAsync("/fr/sites-de-plongee/langer-name", TestContext.Current.CancellationToken));

        // Assert
        var description = System.Text.RegularExpressions.Regex.Match(html, "<meta name=\"description\" content=\"([^\"]*)\"").Groups[1].Value;
        Assert.Contains($"indice de plongée {French(8.4m)}/10", description);
        Assert.True(description.Length <= 160, description);
    }

    /// <summary>Das Dezimalzeichen von fr-CH hängt von ICU ab: Linux schreibt ein Komma, macOS einen Punkt.</summary>
    private static string French(decimal value) => value.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("fr-CH"));

    private static List<System.Text.Json.JsonElement> JsonLdGraph(string html)
    {
        var json = System.Text.RegularExpressions.Regex.Match(html, "<script type=\"application/ld\\+json\">(.*?)</script>", System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value;
        using var document = System.Text.Json.JsonDocument.Parse(json);
        Assert.Equal("https://schema.org", document.RootElement.GetProperty("@context").GetString());
        return [.. document.RootElement.GetProperty("@graph").EnumerateArray().Select(e => e.Clone())];
    }

    private static IReadOnlyList<WeatherHourForecast> Hours(DateTime start) =>
        [.. Enumerable.Range(0, 24).Select(hour => new WeatherHourForecast(
            start.AddHours(hour),
            8 + hour / 4m,
            hour == 14 ? 2.0m : 0m,
            hour is >= 9 and <= 16 ? 30 : 0,
            hour == 14 ? WeatherSymbol.Rain : WeatherSymbol.PartlyCloudy,
            hour is >= 8 and <= 17,
            hour == 15 ? 15m : 6m,
            hour == 15 ? 28m : 10m,
            220))];

    [Fact]
    public async Task Die_Stroemung_erscheint_als_Kachel_mit_Einstufung_Geschwindigkeit_und_Richtung()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/sites-de-plongee/" + WithForecast, TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Contains("Courant", text);
        Assert.Contains("calme", text);
        Assert.Contains("2 cm/s vers le nord-est · 5–30 m", text);
        Assert.Contains("rotate(45deg)", html);
    }

    [Fact]
    public async Task Das_Tiefenprofil_beschriftet_Ober_und_Unterkante_der_Sprungschicht_auf_der_Tiefenachse()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithForecast, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["12 m", "18 m"], Regex.Matches(html, "<text [^>]*data-thermocline-depth[^>]*>([^<]*)</text>").Select(m => m.Groups[1].Value));
    }

    [Fact]
    public async Task Ohne_Titelbild_zeigt_der_Hero_die_Sprungschicht_von_heute_als_Band_mit_Tiefenangaben()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithoutPhoto, TestContext.Current.CancellationToken);

        // Assert
        var hero = html[..html.IndexOf("</section>", StringComparison.Ordinal)];
        Assert.Contains("data-thermocline-band", hero);
        Assert.Equal(["15 m", "30 m"], Regex.Matches(hero, "<span [^>]*data-thermocline-depth[^>]*>([^<]*)</span>").Select(m => m.Groups[1].Value));
        Assert.DoesNotContain("stroke-dasharray", hero);
    }

    [Fact]
    public async Task Ohne_Sprungschicht_zeigt_der_Hero_weder_Band_noch_Linie()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + River, TestContext.Current.CancellationToken);

        // Assert
        var hero = html[..html.IndexOf("</section>", StringComparison.Ordinal)];
        Assert.Contains("data-mixed", hero);
        Assert.DoesNotContain("data-thermocline", hero);
        Assert.DoesNotContain("<line ", hero);
    }

    [Fact]
    public async Task Der_Verlauf_des_Index_steht_klein_neben_der_Zahl_und_die_Kacheln_zeigen_Mini_Diagramme()
    {
        // Arrange
        app.SiteHistory.Answer = query => query.DiveSiteId == ForecastSiteId
            ? new SiteIndexHistory(
                [HistoryDay(16, 6.0m, "rules-1.2", AlgaeLevel.Low), HistoryDay(17, 7.0m, "rules-1.3", AlgaeLevel.Medium), HistoryDay(18, 8.4m, "rules-1.3", AlgaeLevel.Low)],
                [new RuleChange(new DateOnly(2026, 10, 17), "rules-1.3")])
            : new SiteIndexHistory([], []);
        using var browser = app.Browser();

        // Act
        var html = WebUtility.HtmlDecode(await browser.GetStringAsync("/fr/sites-de-plongee/" + WithForecast, TestContext.Current.CancellationToken));

        // Assert
        var head = html[html.IndexOf("class=\"conditions-head\"", StringComparison.Ordinal)..html.IndexOf("class=\"conditions-grid\"", StringComparison.Ordinal)];
        Assert.Contains("class=\"index-trend\"", head);
        Assert.Contains("aria-label=\"Indice de plongée du 16.10.2026 au 18.10.2026\"", head);
        Assert.Contains("16.10.–18.10.", head);
        Assert.Contains("class=\"marker\"", head);
        Assert.DoesNotContain("id=\"history\"", html);
        Assert.Contains("aria-label=\"Visibilité près de la rive sur les 30 derniers jours\"", html);
        Assert.Contains("aria-label=\"Vent le plus fort des 5 prochains jours\"", html);
        Assert.Contains("aria-label=\"Algues sur les 30 derniers jours\"", html);
    }

    [Fact]
    public async Task Das_kleine_Index_Diagramm_hat_eine_feste_Achse_von_0_bis_10_und_skaliert_nicht_auf_die_Werte()
    {
        // Arrange: Bei fester Achse liegen 4 und 6 nahe der Mitte. Automatisch skaliert lägen sie am unteren und oberen Rand (y 94 und 6).
        app.SiteHistory.Answer = query => query.DiveSiteId == ForecastSiteId
            ? new SiteIndexHistory([HistoryDay(17, 4.0m, "rules-1.3", AlgaeLevel.Low), HistoryDay(18, 6.0m, "rules-1.3", AlgaeLevel.Low)], [])
            : new SiteIndexHistory([], []);
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithForecast, TestContext.Current.CancellationToken);

        // Assert
        var trend = html[html.IndexOf("class=\"index-trend\"", StringComparison.Ordinal)..html.IndexOf("class=\"index-label\"", StringComparison.Ordinal)];
        var line = Regex.Match(trend, "class=\"line\" d=\"([^\"]+)\"").Groups[1].Value;
        Assert.StartsWith("M0 58.8", line);
        Assert.EndsWith("1000 41.2", line);
    }

    [Fact]
    public async Task Ohne_Verlauf_fehlen_das_kleine_Diagramm_neben_dem_Index_und_das_Mini_Diagramm_fuer_Sicht()
    {
        // Arrange
        app.SiteHistory.Answer = _ => new SiteIndexHistory([], []);
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + WithForecast, TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("class=\"index-trend\"", html);
        Assert.DoesNotContain("Sicht in Ufernähe der letzten 30 Tage", WebUtility.HtmlDecode(html));
    }

    private static HistoryDay HistoryDay(int october, decimal index, string modelVersion, AlgaeLevel algae) =>
        new(new DateOnly(2026, 10, october), index, index, 5.4m, 7.7m, ClaritySource.Sentinel2Shore, 2, 12m, algae, modelVersion);

    private static ForecastDay Day(int october, decimal? index, ReasonCode[] reasons) => new(
        new DateOnly(2026, 10, october), index is null ? (byte)1 : (byte)3, index, index is null ? null : ProfileSource.Model3d,
        index is null ? null : 15.2m, 15.0m, 11.4m, 7.9m, 12m, 18m, 7.5m, new DateOnly(2026, 10, 15), VisibilityIndicator.Good, 18m,
        2, 9m, 15m, 1.2m, AlgaeLevel.Low, reasons);

    [Theory]
    [InlineData("/de/tauchplaetze/", "Wassertemperatur", "mittel", "steigt", "Die Moderation hat die Schwellen")]
    [InlineData("/en/dive-sites/", "Water temperature", "medium", "rising", "The moderators set the thresholds")]
    [InlineData("/fr/sites-de-plongee/", "Température de l'eau", "moyen", "en hausse", "La modération a fixé les seuils")]
    [InlineData("/it/siti-di-immersione/", "Temperatura dell'acqua", "media", "in aumento", "La moderazione ha fissato le soglie")]
    public async Task Ein_Flussplatz_zeigt_Wassertemperatur_und_Abfluss_mit_Einordnung_Trend_Station_und_Legende_in_jeder_Sprache(string path, string tile, string level, string trend, string legend)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync(path + River, TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Contains(tile, text);
        Assert.Contains(level, text);
        Assert.Contains(trend, text);
        Assert.Contains("Rhein – Rheinfelden", text);
        Assert.Contains(legend, text);
        Assert.Contains("data-discharge=\"Medium\"", html);
        Assert.Contains("data-water-temperature", html);
    }

    [Fact]
    public async Task Die_Kachel_naechste_Fuellstation_zeigt_die_Stationen_im_Umkreis_sonst_den_Hinweis_mit_Link_nach_Distanz()
    {
        // Arrange
        using var browser = app.Browser();
        var station = new Tauchplaetze.Core.Features.FillingStations.FillingStationListItem(
            "tsk-zuerich", "TSK Zürich", "Zürich", "ZH", Tauchplaetze.Core.Features.FillingStations.FillingStationOperator.Shop, false,
            Tauchplaetze.Core.Features.FillingStations.FillingStationAccess.Public, [], Tauchplaetze.Core.Features.FillingStations.SusvCredit.None, 47.37, 8.53, 6.2);

        // Act
        var none = await browser.GetStringAsync("/de/tauchplaetze/" + Slug, TestContext.Current.CancellationToken);
        app.NearbyStations.Answer = _ => [station];
        var near = await browser.GetStringAsync("/en/dive-sites/" + Slug, TestContext.Current.CancellationToken);
        app.NearbyStations.Answer = _ => [];

        // Assert
        Assert.Contains("Keine Füllstation im Umkreis von 10 km.", VisibleText.Of(none));
        Assert.Contains("/de/fuellstationen?lat=", none);
        Assert.Contains("href=\"/en/filling-stations/tsk-zuerich\"", near);
        Assert.Contains("6.2 km", VisibleText.Of(near));
    }

    [Fact]
    public async Task Ein_Platz_am_See_zeigt_keinen_Abfluss()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("data-discharge", html);
    }

    internal static SiteDischarge RiverDischarge()
    {
        var now = DateTimeOffset.UtcNow;
        var hours = Enumerable.Range(0, 48).Select(h => new DischargeHour(now.AddHours(h - 47), 300 + h)).ToList();
        return new SiteDischarge("2091", "Rhein – Rheinfelden", 347, now.AddMinutes(-10), false, DischargeLevel.Medium,
            new DischargeThresholds(200, 300, 600), true, 280, DischargeTrend.Rising, 14, hours,
            [.. Enumerable.Range(0, 7).Select(d => new DischargeDay(DateOnly.FromDateTime(now.UtcDateTime).AddDays(d - 6), 290 + d))],
            [.. Enumerable.Range(1, 72).Select(h => new DischargeHour(now.AddHours(h), 340 - h))],
            new WaterTemperature(16.6m, now.AddMinutes(-10), false),
            new DischargeForecast(now.AddHours(-4), false, [new DischargeForecastDay(new DateOnly(2026, 10, 18), 250, DischargeLevel.Low)]));
    }

    [Theory]
    [InlineData("/de/tauchplaetze/", "Vorhersage BAFU", "nicht geprüft", "Abfluss gering")]
    [InlineData("/en/dive-sites/", "BAFU forecast", "not checked", "Discharge low")]
    [InlineData("/fr/sites-de-plongee/", "Prévision de l'OFEV", "non vérifiée", "Débit faible")]
    [InlineData("/it/siti-di-immersione/", "Previsione UFAM", "non verificata", "Portata bassa")]
    public async Task Ein_Flussplatz_zeigt_die_Vorhersage_des_BAFU_gestrichelt_mit_Hinweis_und_den_Abfluss_pro_Tag(string path, string forecast, string note, string day)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync(path + River, TestContext.Current.CancellationToken);
        var text = VisibleText.Of(html);

        // Assert
        Assert.Contains("class=\"forecast\"", html);
        Assert.Contains(forecast, text);
        Assert.Contains(note, text);
        Assert.Contains(day, text);
    }

    [Fact]
    public async Task Eine_ungepruefte_Vorhersage_des_Abflusses_ist_in_der_Kachel_eines_kuenftigen_Tages_als_ungeprueft_markiert()
    {
        // Arrange: heute und morgen, die Vorhersage für morgen ist nur automatisch gerechnet.
        using var browser = app.Browser();
        var discharge = RiverDischarge() with
        {
            Forecast = new DischargeForecast(DateTimeOffset.UtcNow.AddHours(-4), false, [new DischargeForecastDay(new DateOnly(2026, 10, 19), 250, DischargeLevel.Low)]),
        };
        var answer = app.Discharge.Answer;
        var forecast = await app.Forecasts.Handle(new GetSiteForecastQuery(RiverSiteId), TestContext.Current.CancellationToken);
        app.Discharge.Answer = query => query.DiveSiteId == RiverSiteId ? discharge : null;
        app.Forecasts.Add(RiverSiteId, new SiteForecast([Day(18, 7.2m, [ReasonCode.Windy]), Day(19, 6.8m, [ReasonCode.ClarityStale])], DateTimeOffset.UtcNow, [], WaterBodyType.River));

        // Act
        var html = await browser.GetStringAsync("/de/tauchplaetze/" + River, TestContext.Current.CancellationToken);

        // Assert
        app.Discharge.Answer = answer;
        app.Forecasts.Add(RiverSiteId, forecast);
        Assert.Single(Regex.Matches(html, "class=\"day-unchecked\""));
        Assert.Contains(">Satellit alt<", html);
        Assert.Contains("title=\"Satellitenbild älter\"", WebUtility.HtmlDecode(html));
    }

    [Theory]
    [InlineData("/de/tauchplaetze/", "Temperatur nach Tiefe", "See", "Algen")]
    [InlineData("/en/dive-sites/", "Temperature by depth", "lake", "Algae")]
    [InlineData("/fr/sites-de-plongee/", "Température selon la profondeur", "lac", "Algues")]
    [InlineData("/it/siti-di-immersione/", "Temperatura per profondità", "lago", "Alghe")]
    public async Task Ein_Flussplatz_zeigt_kein_Tiefenprofil_keine_Algen_und_keine_Texte_zum_See(string path, string profile, string lake, string algae)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync(path + River, TestContext.Current.CancellationToken);
        var conditions = VisibleText.Of(Regex.Match(html, "aria-labelledby=\"conditions\"[\\s\\S]*?class=\"sources\"[\\s\\S]*?</p>").Value);

        // Assert
        Assert.DoesNotContain(profile, conditions);
        Assert.DoesNotContain(algae, conditions);
        Assert.DoesNotMatch($"(?i)\\b{lake}\\b", conditions);
        Assert.DoesNotContain("Alplakes", conditions);
    }
}
