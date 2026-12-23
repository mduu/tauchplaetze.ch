using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Caching;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.FillingStations.Commands;
using Tauchplaetze.Core.Features.FillingStations.Queries;
using Tauchplaetze.Core.Features.Susv.Commands;
using Tauchplaetze.Core.Tests.Features.Forecasts;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.FillingStations;

/// <remarks>Die Karte «Füllstationen» des SUSV ist echt (22.12.2026), ohne Kontaktdaten. 52 Einträge. swisstopo antwortet mit Zürich, ausser es ist anders gesetzt.</remarks>
public class FillingStationImportTests(SqlServer sql) : SqlTest(sql)
{
    private const int SevenOceans = 15728;

    private const int TauchclubSolothurn = 122030;

    private const int ClubNyon = 36881;

    [SqlFact]
    public async Task Der_erste_Lauf_veroeffentlicht_alle_Eintraege_als_Erstbestand_mit_Betreiber_Zugang_und_Kanton()
    {
        // Arrange
        Sql.Sources.Overrides["geometry=7.425907"] = TestData.Read("swisstopo", "identify-canton-so.json");

        // Act
        var result = await Import();

        // Assert
        var stations = await Stations();
        Assert.Equal((52, 52, 0, false), (result.Stations, result.New, result.Removed, result.Failed));
        Assert.All(stations, s => Assert.Equal((FillingStationStatus.Published, true), (s.Status, s.IsInitialStock)));
        var sevenOceans = stations.Single(s => s.SusvId == SevenOceans);
        Assert.Equal((FillingStationOperator.Shop, FillingStationAccess.Public, "ZH", "Horgen"), (sevenOceans.Operator, sevenOceans.Access, sevenOceans.Canton, sevenOceans.Locality));
        Assert.Equal(FillingStationAccess.MembersOnly, stations.Single(s => s.SusvId == ClubNyon).Access);
        var solothurn = stations.Single(s => s.SusvId == TauchclubSolothurn);
        Assert.Equal((FillingStationOperator.Other, FillingStationAccess.Unknown, true, "SO"), (solothurn.Operator, solothurn.Access, solothurn.HasOutdoorFilling, solothurn.Canton));
        Assert.Equal("https://susv.ch/fr/supporter/7oceans-gmbh/", sevenOceans.Translations.Single(t => t.Culture == "fr").SusvDetailUrl);
        Assert.DoesNotContain(Sql.RawData.Files.Keys, k => k.Contains("canton", StringComparison.Ordinal) && !k.Contains("fillingstations/", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Ein_Club_mit_Tag_Supporter_bleibt_Club_und_Nitrox_kommt_aus_dem_Tag()
    {
        // Act
        await Import();

        // Assert
        var tiefenstein = (await Stations()).Single(s => s.SusvId == 15974);
        Assert.Equal(FillingStationOperator.Club, tiefenstein.Operator);
        Assert.Equal([FillingGas.Nitrox], tiefenstein.Gases.Select(g => g.Gas));
    }

    [SqlFact]
    public async Task Ausserhalb_des_Tags_des_Abgleichs_ruft_der_Job_nichts_ab()
    {
        // Arrange
        await Import();
        Sql.Sources.Requests.Clear();

        // Act
        var result = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());

        // Assert
        Assert.True(result.NotDue);
        Assert.Empty(Sql.Sources.Requests);
    }

    [SqlFact]
    public async Task Am_Montag_laeuft_der_Abgleich_und_fragt_nur_fuer_Stationen_ohne_Kanton_bei_swisstopo()
    {
        // Arrange
        await Import();
        Sql.Sources.Requests.Clear();
        Sql.Time.Now = new DateTimeOffset(2026, 10, 19, 4, 30, 0, TimeSpan.Zero);

        // Act
        var result = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());

        // Assert
        Assert.Equal((false, 0), (result.NotDue, result.New));
        Assert.Equal(3, Sql.Sources.Requests.Count);
    }

    [SqlFact]
    public async Task Scheitert_der_Abgleich_am_Montag_holt_ihn_der_Dienstag_nach()
    {
        // Arrange
        await Import();
        Sql.Sources.Statuses["/de/api/v1/map-result"] = HttpStatusCode.NotFound;
        Sql.Time.Now = new DateTimeOffset(2026, 10, 19, 4, 30, 0, TimeSpan.Zero);
        var monday = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());
        Sql.Sources.Statuses.Clear();
        Sql.Time.Now = new DateTimeOffset(2026, 10, 20, 4, 30, 0, TimeSpan.Zero);

        // Act
        var tuesday = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());
        Sql.Time.Now = new DateTimeOffset(2026, 10, 21, 4, 30, 0, TimeSpan.Zero);
        var wednesday = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());

        // Assert
        Assert.Equal((true, false, false), (monday.Failed, tuesday.NotDue || tuesday.Failed, wednesday.Failed));
        Assert.True(wednesday.NotDue);
    }

    [SqlFact]
    public async Task Fehlt_eine_Sprache_bleibt_der_Abgleich_faellig_und_der_naechste_Tag_holt_die_Texte_nach()
    {
        // Arrange
        Sql.Sources.Statuses["/it/api/v1/map-result"] = HttpStatusCode.NotFound;
        Sql.Time.Now = new DateTimeOffset(2026, 10, 19, 4, 30, 0, TimeSpan.Zero);
        var monday = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());
        Sql.Sources.Statuses.Clear();
        Sql.Time.Now = new DateTimeOffset(2026, 10, 20, 4, 30, 0, TimeSpan.Zero);

        // Act
        var tuesday = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());

        // Assert
        Assert.Equal(["it"], monday.MissingCultures);
        Assert.Equal((false, false), (tuesday.NotDue, tuesday.Failed));
        Assert.Empty(tuesday.MissingCultures ?? []);
        var sevenOceans = (await Stations()).Single(s => s.SusvId == SevenOceans);
        Assert.NotNull(sevenOceans.Translations.Single(t => t.Culture == "it").SusvDetailUrl);
    }

    [SqlFact]
    public async Task Ein_neuer_Eintrag_nach_dem_Erstbestand_bleibt_verborgen_bis_zur_Bestaetigung()
    {
        // Arrange
        await Import();
        Sql.Sources.SusvMaps["fillingstation-de"] = WithNewEntry(TestData.Read("susv", "map-fillingstation-de.json"), 999001, "Neue Füllstation am See");

        // Act
        var result = await Import();

        // Assert
        Assert.Equal(1, result.New);
        var station = (await Stations()).Single(s => s.SusvId == 999001);
        Assert.Equal((FillingStationStatus.Hidden, false, null), (station.Status, station.IsInitialStock, station.FirstPublishedAt));
        var found = await Query<FindFillingStationsQuery, FoundFillingStations>(new FindFillingStationsQuery("de", "Neue Füllstation"));
        Assert.Equal(0, found.Total);
    }

    [SqlFact]
    public async Task Ein_von_der_Redaktion_geaenderter_Name_bleibt_die_Website_folgt_dem_SUSV_und_der_Vermerk_heisst_Grundlage()
    {
        // Arrange
        await Import();
        await Change(SevenOceans, s => s.Name = "7Oceans Tauchcenter Horgen");
        var json = TestData.Read("susv", "map-fillingstation-de.json")
            .Replace("\"title\": \"7Oceans GmbH\"", "\"title\": \"7Oceans AG\"", StringComparison.Ordinal)
            .Replace("https://www.7oceans.ch\"", "https://7oceans.ch/fuellen\"", StringComparison.Ordinal);
        Sql.Sources.SusvMaps["fillingstation-de"] = json;

        // Act
        await Import();

        // Assert
        var station = (await Stations()).Single(s => s.SusvId == SevenOceans);
        Assert.Equal(("7Oceans Tauchcenter Horgen", "https://7oceans.ch/fuellen", "7Oceans AG"), (station.Name, station.WebsiteUrl, station.SusvName));
        var detail = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(station.Slug, "it"));
        Assert.Equal(SusvAttribution.BasedOnSusv, detail!.Susv.Attribution);
        Assert.Equal("https://susv.ch/it/supporter/7oceans-gmbh/", detail.Susv.Url);
    }

    [SqlFact]
    public async Task Eine_neue_Koordinate_und_ein_neues_Telefon_des_SUSV_kommen_an_und_der_Kanton_wird_neu_bestimmt()
    {
        // Arrange
        await Import();
        Sql.Sources.SusvMaps["fillingstation-de"] = TestData.Read("susv", "map-fillingstation-de.json")
            .Replace("\"lat\": \"47.2606658\"", "\"lat\": \"47.2706658\", \"phone\": \"Telefon neu\"", StringComparison.Ordinal);
        Sql.Sources.Overrides[",47.270666"] = TestData.Read("swisstopo", "identify-canton-so.json");

        // Act
        await Import();

        // Assert
        var station = (await Stations()).Single(s => s.SusvId == SevenOceans);
        Assert.Equal((47.270666, "Telefon neu", "SO"), (station.Location.Y, station.Phone, station.Canton));
    }

    [SqlFact]
    public async Task Unveraenderte_Angaben_tragen_den_Vermerk_des_SUSV_ohne_Entfernen_durch_einen_Admin()
    {
        // Arrange
        await Import();
        var slug = (await Stations()).Single(s => s.SusvId == SevenOceans).Slug;
        var before = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(slug, "de"));
        await Change(SevenOceans, s => s.SusvAttributionRemoved = true);

        // Act
        var after = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(slug, "de"));

        // Assert
        Assert.Equal(SusvAttribution.FromSusv, before!.Susv.Attribution);
        Assert.Equal(SusvCredit.None, after!.Susv);
    }

    [SqlTheory]
    [InlineData("leer")]
    [InlineData("404")]
    public async Task Eine_leere_oder_fehlende_Antwort_entfernt_nichts(string failure)
    {
        // Arrange
        await Import();
        if (failure == "leer")
        {
            Sql.Sources.SusvMaps["fillingstation-de"] = """{"content":{"entries":[]}}""";
        }
        else
        {
            Sql.Sources.Statuses["/de/api/v1/map-result"] = HttpStatusCode.NotFound;
        }

        // Act
        var first = await Import();
        var second = await Import();

        // Assert
        Assert.True(first.Failed && second.Failed);
        Assert.All(await Stations(), s => Assert.Null(s.SusvRemovedAt));
    }

    [SqlFact]
    public async Task Ein_zu_kurzer_erster_Lauf_legt_keinen_Erstbestand_an_und_der_naechste_vollstaendige_veroeffentlicht_alle()
    {
        // Arrange
        var full = TestData.Read("susv", "map-fillingstation-de.json");
        var node = System.Text.Json.Nodes.JsonNode.Parse(full)!;
        var entries = node["content"]!["entries"]!.AsArray();
        while (entries.Count > 5)
        {
            entries.RemoveAt(entries.Count - 1);
        }

        Sql.Sources.SusvMaps["fillingstation-de"] = node.ToJsonString();

        // Act
        var partial = await Import();
        Sql.Sources.SusvMaps["fillingstation-de"] = full;
        var complete = await Import();

        // Assert
        Assert.True(partial.Failed);
        Assert.Equal(52, complete.New);
        Assert.All(await Stations(), s => Assert.Equal(FillingStationStatus.Published, s.Status));
    }

    [SqlFact]
    public async Task Ein_Eintrag_gilt_erst_nach_zwei_Laeufen_ohne_ihn_als_beim_SUSV_entfernt()
    {
        // Arrange
        await Import();
        Sql.Sources.SusvMaps["fillingstation-de"] = Without(TestData.Read("susv", "map-fillingstation-de.json"), SevenOceans);

        // Act
        var first = await Import();
        var second = await Import();

        // Assert
        Assert.Equal((0, 1), (first.Removed, second.Removed));
        Assert.NotNull((await Stations()).Single(s => s.SusvId == SevenOceans).SusvRemovedAt);
    }

    [SqlFact]
    public async Task Der_Erstbestand_kommt_nur_in_eine_leere_Tabelle_und_haelt_Verworfenes_verborgen()
    {
        // Act
        var first = await Seed();
        var second = await Seed();

        // Assert
        var stations = await Stations();
        Assert.Equal((stations.Count, 0), (first.Added, second.Added));
        Assert.All(stations.Where(s => s.Status == FillingStationStatus.Published), s => Assert.True(s.IsInitialStock));
        Assert.All(stations.Where(s => s.Status == FillingStationStatus.Hidden), s => Assert.False(s.IsInitialStock));
        Assert.All(stations, s => Assert.NotNull(s.Canton));
        Assert.Equal(["scuba-viva", "scuba-viva-winterthur"], stations.Where(s => s.Name == "Scuba Viva").Select(s => s.Slug).Order());
    }

    [SqlFact]
    public async Task Nach_dem_Erstbestand_laeuft_der_Abgleich_sofort_legt_nichts_neu_an_und_behaelt_die_Bereinigung()
    {
        // Arrange
        await Seed();
        var seeded = await Stations();
        Sql.Sources.Requests.Clear();

        // Act
        var result = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());

        // Assert
        var stations = await Stations();
        Assert.Equal((52, 0, false, false), (result.Stations, result.New, result.NotDue, result.Failed));
        Assert.Equal(seeded.Count, stations.Count);
        Assert.Equal(3, Sql.Sources.Requests.Count);
        Assert.Equal(seeded.OrderBy(s => s.Id).Select(s => s.Canton), stations.OrderBy(s => s.Id).Select(s => s.Canton));
        var bikeAndDive = stations.Single(s => s.SusvId == 23806);
        Assert.Equal(seeded.Single(s => s.SusvId == 23806).Location, bikeAndDive.Location);
        Assert.Equal("https://susv.ch/de/supporter/bike-dive-gmbh/", bikeAndDive.Translations.Single(t => t.Culture == "de").SusvDetailUrl);
        var dawata = stations.Single(s => s.SusvId == 119688);
        Assert.Equal(("Ostermundigen", "https://www.dawata.ch/", "node/13376742439"), (dawata.Locality, dawata.WebsiteUrl, dawata.OsmId));
    }

    [SqlFact]
    public async Task Fehlt_eine_Sprache_zaehlt_der_Lauf_nicht_als_Abgleich_ohne_den_Eintrag()
    {
        // Arrange
        await Import();
        Sql.Sources.SusvMaps["fillingstation-de"] = Without(TestData.Read("susv", "map-fillingstation-de.json"), SevenOceans);
        Sql.Sources.Statuses["/it/api/v1/map-result"] = HttpStatusCode.NotFound;

        // Act
        var first = await Import();
        var second = await Import();

        // Assert
        Assert.Equal((0, 0), (first.Removed, second.Removed));
        Assert.Null((await Stations()).Single(s => s.SusvId == SevenOceans).SusvRemovedAt);
    }

    [SqlFact]
    public async Task Scheitert_der_Import_der_Eintraege_laeuft_der_Abgleich_der_Stationen_und_danach_kommt_die_Exception()
    {
        // Arrange
        Sql.RawData.FailingPrefix = "susv/";

        // Act
        var sync = () => Command<SyncSusvCommand, SyncSusvResult>(new SyncSusvCommand());

        // Assert
        await Assert.ThrowsAsync<IOException>(sync);
        Assert.Equal(52, (await Stations()).Count);
    }

    private Task<SeedFillingStationsResult> Seed() =>
        Command<SeedFillingStationsCommand, SeedFillingStationsResult>(new SeedFillingStationsCommand());

    private Task<ImportSusvFillingStationsResult> Import() =>
        Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand(Force: true));

    private async Task<List<Data.Entities.FillingStation>> Stations()
    {
        await using var scope = Sql.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TauchplaetzeDbContext>().FillingStations.AsNoTracking()
            .Include(s => s.Translations).Include(s => s.Gases)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Steht für eine Änderung der Redaktion, bis es sie gibt (Story 016, Etappe 2).</summary>
    private async Task Change(int susvId, Action<Data.Entities.FillingStation> change)
    {
        await using var scope = Sql.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TauchplaetzeDbContext>();
        change(await dbContext.FillingStations.SingleAsync(s => s.SusvId == susvId, TestContext.Current.CancellationToken));
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        await Sql.Services.GetRequiredService<PublicDataCache>().Evict(PublicCacheTags.All, TestContext.Current.CancellationToken);
    }

    private static string WithNewEntry(string json, int id, string title)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        var entries = node["content"]!["entries"]!.AsArray();
        var copy = entries[0]!.DeepClone();
        copy["id"] = id;
        copy["title"] = title;
        copy["detailUrl"] = $"https://susv.ch/de/neu-{id}/";
        entries.Add(copy);
        return node.ToJsonString();
    }

    private static string Without(string json, int id)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        var entries = node["content"]!["entries"]!.AsArray();
        entries.Remove(entries.Single(e => (int)e!["id"]! == id));
        return node.ToJsonString();
    }
}
