using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Caching;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.FillingStations.Commands;
using Tauchplaetze.Core.Features.FillingStations.Queries;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Tests.Features.Forecasts;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.FillingStations;

/// <remarks>Erstbestand aus der echten Karte des SUSV (52 Stationen). swisstopo antwortet mit Zürich, Solothurn ist gesetzt.</remarks>
public class FindFillingStationsTests(SqlServer sql) : SqlTest(sql)
{
    [SqlFact]
    public async Task Mehrere_Gase_gelten_zusammen_Zugang_und_Betreiber_je_eines_davon()
    {
        // Arrange
        await Import();

        // Act
        var nitrox = await Find(new FindFillingStationsQuery("de", Gases: [FillingGas.Nitrox]));
        var nitroxAndAir = await Find(new FindFillingStationsQuery("de", Gases: [FillingGas.Nitrox, FillingGas.Air]));
        var clubsOrOthers = await Find(new FindFillingStationsQuery("de", Operators: [FillingStationOperator.Club, FillingStationOperator.Other]));
        var membersOrUnknown = await Find(new FindFillingStationsQuery("de", Accesses: [FillingStationAccess.MembersOnly, FillingStationAccess.Unknown]));

        // Assert
        Assert.Equal(["Pro Dive Shop & School GmbH", "Tiefenstein UnterwasserWelten"], nitrox.MapStations.Select(s => s.Name));
        Assert.Equal(nitrox.MapStations.Select(s => s.Name), nitroxAndAir.MapStations.Select(s => s.Name));
        Assert.DoesNotContain(clubsOrOthers.MapStations, s => s.Operator == FillingStationOperator.Shop);
        Assert.DoesNotContain(membersOrUnknown.MapStations, s => s.Access == FillingStationAccess.Public);
        Assert.Equal(52, clubsOrOthers.StationCount);
    }

    [SqlFact]
    public async Task Eine_Station_ohne_Angaben_zu_Gasen_oder_mit_Nitrox_gilt_als_Station_fuer_Luft_und_der_Filter_zeigt_nur_gefuellte_Gase()
    {
        // Arrange
        await Import();

        // Act
        var air = await Find(new FindFillingStationsQuery("de", Gases: [FillingGas.Air]));

        // Assert
        Assert.Equal(52, air.Total);
        Assert.Contains(air.MapStations, s => s.Name == "Tiefenstein UnterwasserWelten");
        Assert.Equal([FillingGas.Air, FillingGas.Nitrox], air.Gases);
    }

    [SqlFact]
    public async Task Region_und_Aussenfuellanlage_filtern_nach_Kanton_und_Text_des_SUSV()
    {
        // Arrange
        Sql.Sources.Overrides["geometry=7.425907"] = TestData.Read("swisstopo", "identify-canton-so.json");
        await Import();

        // Act
        var mittelland = await Find(new FindFillingStationsQuery("de", Regions: [SwissRegion.Mittelland]));
        var outdoor = await Find(new FindFillingStationsQuery("de", OutdoorOnly: true));

        // Assert
        Assert.Equal(["Füllstation bei Tauchshop Tec Diving", "Füllstation beim Tauchclub Solothurn"], mittelland.MapStations.Select(s => s.Name));
        Assert.Equal(3, outdoor.Total);
    }

    [SqlFact]
    public async Task Mit_Standort_sortiert_die_Liste_nach_Distanz_sonst_alphabetisch()
    {
        // Arrange
        await Import();

        // Act
        var near = await Find(new FindFillingStationsQuery("de", Latitude: 47.36, Longitude: 8.54));
        var plain = await Find(new FindFillingStationsQuery("de"));

        // Assert
        Assert.True(near.ByDistance);
        Assert.Equal("TSK Zürich", near.Stations[0].Name);
        Assert.Equal("7Oceans GmbH", plain.Stations[0].Name);
        Assert.Null(plain.Stations[0].DistanceKm);
        Assert.Equal((30, 2), (plain.Stations.Count, plain.PageCount));
    }

    [SqlFact]
    public async Task Die_Kachel_zeigt_die_zwei_naechsten_Stationen_im_Umkreis_von_10_km_sonst_keine()
    {
        // Arrange
        await Import();

        // Act
        var zurich = await Query<GetNearbyFillingStationsQuery, IReadOnlyList<FillingStationListItem>>(new GetNearbyFillingStationsQuery(47.36, 8.54, "de"));
        var grimsel = await Query<GetNearbyFillingStationsQuery, IReadOnlyList<FillingStationListItem>>(new GetNearbyFillingStationsQuery(46.57, 8.33, "de"));

        // Assert
        Assert.Equal(["TSK Zürich", "Füllstation bei Wassersportzentrum Zürich-Tiefenbrunnen, WZT"], zurich.Select(s => s.Name));
        Assert.All(zurich, s => Assert.True(s.DistanceKm <= 10));
        Assert.Empty(grimsel);
    }

    [SqlTheory]
    [InlineData(null, true)]
    [InlineData(13, true)]
    [InlineData(11, false)]
    public async Task Ein_Stand_aelter_als_12_Monate_oder_ohne_Pruefung_gilt_als_alt(int? monthsAgo, bool stale)
    {
        // Arrange
        await Import();
        await using (var scope = Sql.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<TauchplaetzeDbContext>();
            var station = await dbContext.FillingStations.SingleAsync(s => s.Name == "TSK Zürich", TestContext.Current.CancellationToken);
            station.CheckedAt = monthsAgo is { } months ? DateOnly.FromDateTime(Sql.Time.Now.UtcDateTime).AddMonths(-months) : null;
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var detail = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery("tsk-zuerich", "de"));

        // Assert
        Assert.Equal(stale, detail!.IsStale);
    }

    [SqlFact]
    public async Task Eine_unbekannte_oder_verborgene_Station_hat_keine_Seite()
    {
        // Arrange
        await Import();
        var hidden = await Hide(15728);

        // Act
        var unknown = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery("gibt-es-nicht", "de"));
        var hiddenPage = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(hidden, "de"));

        // Assert
        Assert.Equal((null, null), (unknown, hiddenPage));
    }

    private async Task<string> Hide(int susvId)
    {
        await using var scope = Sql.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TauchplaetzeDbContext>();
        var station = await dbContext.FillingStations.SingleAsync(s => s.SusvId == susvId, TestContext.Current.CancellationToken);
        station.Status = FillingStationStatus.Hidden;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        await Sql.Services.GetRequiredService<PublicDataCache>().Evict(PublicCacheTags.All, TestContext.Current.CancellationToken);
        return station.Slug;
    }

    private Task<ImportSusvFillingStationsResult> Import() =>
        Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand(Force: true));

    private Task<FoundFillingStations> Find(FindFillingStationsQuery query) => Query<FindFillingStationsQuery, FoundFillingStations>(query);
}
