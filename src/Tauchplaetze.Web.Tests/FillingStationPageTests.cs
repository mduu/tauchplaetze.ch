using System.Net;
using Tauchplaetze.Core.Features.Editorial.Queries;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.FillingStations.Queries;
using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Web.Tests;

public class FillingStationPageTests : IClassFixture<WebApp>
{
    private static readonly FillingStationListItem Wzt = new(
        "fuellstation-bei-wassersportzentrum-zuerich-tiefenbrunnen-wzt", "Füllstation WZT", "Zürich", "ZH", FillingStationOperator.Other, true,
        FillingStationAccess.Unknown, [FillingGas.Air, FillingGas.Nitrox], new SusvCredit(SusvAttribution.FromSusv, "https://susv.ch/de/wzt/"), 47.346, 8.5635, 2.4);

    private readonly WebApp app;

    public FillingStationPageTests(WebApp app)
    {
        this.app = app;
        app.StationFinder.Answer = query => new FoundFillingStations([Wzt], 1, 1, 1, query.Latitude is not null, [Wzt], 52, [FillingGas.Air, FillingGas.Nitrox]);
        app.Station.Answer = query => query.Slug == Wzt.Slug ? Detail(FillingStationAccess.Unknown) : null;
    }

    [Theory]
    [InlineData("/de/fuellstationen", "52 Füllstationen in der Schweiz.", "Aussenfüllanlage")]
    [InlineData("/en/filling-stations", "52 filling stations in Switzerland.", "Outdoor filling station")]
    [InlineData("/fr/stations-de-gonflage", "52 stations de gonflage en Suisse.", "Station de gonflage extérieure")]
    [InlineData("/it/stazioni-di-ricarica", "52 stazioni di ricarica in Svizzera.", "Stazione di ricarica esterna")]
    public async Task Die_Seite_Fuellstationen_zeigt_Liste_Filter_und_Karte_in_jeder_Sprache(string path, string count, string outdoor)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync(path, TestContext.Current.CancellationToken);

        // Assert
        var text = VisibleText.Of(html);
        Assert.Contains(count, text);
        Assert.Contains("Füllstation WZT", text);
        Assert.Contains(outdoor, text);
        Assert.Contains("href=\"https://susv.ch/de/wzt/\"", html);
        Assert.Contains("data-susv-badge", html);
        Assert.Contains("data-stations=", html);
        Assert.Contains("name=\"gas\" value=\"nitrox\"", html);
    }

    [Fact]
    public async Task Ungueltige_Parameter_gelten_als_nicht_gesetzt()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var response = await browser.GetAsync("/de/fuellstationen?gas=helium&gas=1&region=mars&zugang=x&betreiber=Shop%27&lat=abc&lng=999&page=-4&aussen=ja", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var query = app.StationFinder.LastQuery!;
        Assert.Equal((null, null, false, 1), (query.Latitude, query.Longitude, query.OutdoorOnly, query.Page));
        Assert.Empty(query.Gases!);
        Assert.Empty(query.Accesses!);
        Assert.Empty(query.Operators!);
        Assert.Null(query.Regions);
    }

    [Fact]
    public async Task Filter_kommen_aus_der_URL()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        await browser.GetStringAsync("/de/fuellstationen?gas=nitrox&gas=air&region=zurich&zugang=members&betreiber=club&aussen=1&lat=47.36&lng=8.54", TestContext.Current.CancellationToken);

        // Assert
        var query = app.StationFinder.LastQuery!;
        Assert.Equal([FillingGas.Air, FillingGas.Nitrox], query.Gases!.Order());
        Assert.Equal([SwissRegion.Zurich], query.Regions!);
        Assert.Equal([FillingStationAccess.MembersOnly], query.Accesses!);
        Assert.Equal([FillingStationOperator.Club], query.Operators!);
        Assert.Equal((true, 47.36, 8.54), (query.OutdoorOnly, query.Latitude, query.Longitude));
    }

    [Theory]
    [InlineData(FillingStationAccess.MembersOnly, true)]
    [InlineData(FillingStationAccess.Unknown, false)]
    [InlineData(FillingStationAccess.Public, false)]
    public async Task Nur_eine_Station_fuer_Mitglieder_zeigt_den_Hinweis_zur_Mitgliedschaft(FillingStationAccess access, bool expected)
    {
        // Arrange
        app.Station.Answer = _ => Detail(access);
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/fuellstationen/" + Wzt.Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, html.Contains("data-access-notice=\"members\"", StringComparison.Ordinal));
        Assert.Equal(expected, VisibleText.Of(html).Contains("Mitglied werden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Fehlende_Angaben_stehen_einmal_am_Schluss_und_ihre_Abschnitte_fehlen()
    {
        // Arrange
        app.Station.Answer = _ => Detail(FillingStationAccess.Unknown) with { Gases = [] };
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/fuellstationen/" + Wzt.Slug, TestContext.Current.CancellationToken);

        // Assert
        var text = VisibleText.Of(html);
        Assert.Contains("Noch nicht erfasst: Zugang, Gase, Preise, Füllzeiten.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Gase und Preise", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Öffnungszeiten", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Zugang unbekannt", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Eine_vollstaendig_erfasste_Station_nennt_nichts_Fehlendes()
    {
        // Arrange
        app.Station.Answer = _ => Detail(FillingStationAccess.Public) with { FillingHours = "rund um die Uhr" };
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/fuellstationen/" + Wzt.Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("data-missing", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Die_Texte_einer_Station_zeigen_einfaches_Markdown_und_fremdes_HTML_bleibt_Text()
    {
        // Arrange
        app.Station.Answer = _ => Detail(FillingStationAccess.Public) with { Instructions = "**Zuerst** lesen\n- Ventil öffnen\n<script>alert(1)</script>" };
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/fuellstationen/" + Wzt.Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("<strong>Zuerst</strong> lesen", html, StringComparison.Ordinal);
        Assert.Contains("<ul><li>Ventil", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script>alert(1)", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Die_Seite_einer_Station_zeigt_Gase_Stand_und_Anfahrt()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/fr/stations-de-gonflage/" + Wzt.Slug, TestContext.Current.CancellationToken);

        // Assert
        var text = VisibleText.Of(html);
        Assert.Contains("CHF 8.– pro Flasche", text);
        Assert.Contains("Demande le prix à la station", text);
        Assert.Contains("Informations de plus d’un an", text);
        Assert.Contains("https://www.google.com/maps/dir/?api=1&amp;destination=47.34600,8.56350", html);
        Assert.Contains("Informations sans garantie.", text);
    }

    [Fact]
    public async Task Tage_mit_gleichen_Zeiten_stehen_zusammen_und_ob_offen_ist_rechnet_erst_der_Browser()
    {
        // Arrange
        TimeWindow[] hours = [new(new(9, 0), new(12, 0)), new(new(18, 0), new(0, 0))];
        var plan = new OpeningHours(false, [.. new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday }.Select(d => new DayHours(d, hours))], [new(new(2026, 12, 24), new(2027, 1, 2), [])]);
        app.Station.Answer = _ => Detail(FillingStationAccess.Public) with { FillingPlan = plan, OpenDays = [new(new(2026, 12, 24), hours)] };
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/fuellstationen/" + Wzt.Slug, TestContext.Current.CancellationToken);

        // Assert
        var text = VisibleText.Of(html);
        Assert.Matches(@"Mo–Di\s*09:00–12:00, 18:00–24:00\s*Mi\s*geschlossen\s*Do\s*09:00–12:00, 18:00–24:00\s*Fr–So\s*geschlossen\s*24\.12\.2026–02\.01\.2027\s*geschlossen", text);
        Assert.Contains("[[540,720],[1080,1440]]", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-missing=\"FillingHours", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Jetzt offen", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Nur_eine_Ausnahme_sagt_noch_nichts_ueber_die_normalen_Fuellzeiten()
    {
        // Arrange
        var holidays = new OpeningHours(false, [], [new(new(2026, 12, 24), new(2027, 1, 2), [])]);
        app.Station.Answer = _ => Detail(FillingStationAccess.Public) with { FillingHours = null, FillingPlan = holidays, OpenDays = [] };
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync("/de/fuellstationen/" + Wzt.Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("24.12.2026–02.01.2027", VisibleText.Of(html), StringComparison.Ordinal);
        Assert.Matches("data-missing=\"[^\"]*FillingHours", html);
    }

    [Fact]
    public async Task Eine_unbekannte_Station_ergibt_404()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var response = await browser.GetAsync("/de/fuellstationen/gibt-es-nicht", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Die_Seite_einer_Station_traegt_strukturierte_Daten_mit_Adresse_und_dem_Pfad_ueber_die_Fuellstationen()
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        var html = await browser.GetStringAsync($"/fr/stations-de-gonflage/{Wzt.Slug}", TestContext.Current.CancellationToken);

        // Assert
        var graph = JsonLd.GraphOf(html);
        var station = graph.Single(n => n.GetProperty("@type").GetString() == "LocalBusiness");
        Assert.Equal(("Füllstation WZT", "8008", "ZH", "https://wzt.ch"), (station.GetProperty("name").GetString(), station.GetProperty("address").GetProperty("postalCode").GetString(), station.GetProperty("address").GetProperty("addressRegion").GetString(), station.GetProperty("sameAs").GetString()));
        Assert.Equal($"https://tauchplaetze.ch/fr/stations-de-gonflage/{Wzt.Slug}", station.GetProperty("url").GetString());
        var crumbs = graph.Single(n => n.GetProperty("@type").GetString() == "BreadcrumbList").GetProperty("itemListElement").EnumerateArray().Select(i => i.GetProperty("name").GetString()).ToList();
        Assert.Equal(["tauchplaetze.ch", "Stations de gonflage", "Füllstation WZT"], crumbs);
    }

    [Fact]
    public async Task Das_Titelbild_steht_ueber_dem_Kopf_und_in_den_geteilten_Links_ohne_Fotos_fehlt_beides()
    {
        // Arrange
        var hero = new PublicPhoto(Guid.NewGuid(), MediaSection.Station, null, 1600, 900, null, "Anna Muster", null, null, "Eingang", [new(1600, "https://media.example/1600.webp")]);
        app.Station.Answer = _ => Detail(FillingStationAccess.Public);
        using var client = app.Browser();

        // Act
        var without = await client.GetStringAsync("/de/fuellstationen/" + Wzt.Slug, TestContext.Current.CancellationToken);
        app.StationPhotos.Answer = _ => new StationPhotos(hero, [hero with { Id = Guid.NewGuid(), Section = MediaSection.PriceList }]);
        var with = await client.GetStringAsync("/en/filling-stations/" + Wzt.Slug, TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("station-hero", without, StringComparison.Ordinal);
        Assert.True(with.IndexOf("station-hero", StringComparison.Ordinal) < with.IndexOf("station-head", StringComparison.Ordinal));
        Assert.Contains("property=\"og:image\" content=\"https://media.example/1600.webp\"", with, StringComparison.Ordinal);
        Assert.Contains("data-lightbox", with, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Kontaktangaben_kommen_auf_Klick_und_hoechstens_30_Mal_pro_Stunde()
    {
        // Arrange
        app.StationContact.Answer = _ => new FillingStationContact("fuellen@example.org", null, null);
        using var browser = app.Browser();
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var i = 0; i < 31; i++)
        {
            using var response = await browser.PostAsync($"/api/filling-stations/{Wzt.Slug}/contact", null, TestContext.Current.CancellationToken);
            statuses.Add(response.StatusCode);
        }

        // Assert
        Assert.All(statuses.Take(30), s => Assert.Equal(HttpStatusCode.OK, s));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[30]);
    }

    private static FillingStationDetail Detail(FillingStationAccess access) => new(
        Wzt.Slug, Wzt.Name, FillingStationOperator.Other, true, access, null, 47.346, 8.5635, "8008", "Zürich", "ZH", "https://wzt.ch", null, null, false, false,
        [new FillingStationGasItem(FillingGas.Air, "CHF 8.– pro Flasche"), new FillingStationGasItem(FillingGas.Nitrox, null)],
        "Tauchflaschen können an der Aussenfüllanlage gefüllt werden.", null, null, null, null, null, null,
        new SusvCredit(SusvAttribution.FromSusv, "https://susv.ch/de/wzt/"), null, new DateOnly(2025, 1, 10), true, DateTimeOffset.UtcNow);
}
