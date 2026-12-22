using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.FillingStations.Commands;
using Tauchplaetze.Core.Features.FillingStations.Queries;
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
