using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.DiveSites.Queries;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.Editorial.Commands;
using Tauchplaetze.Core.Features.Editorial.Queries;
using Tauchplaetze.Core.Features.Terrain;
using Tauchplaetze.Core.Features.Terrain.Commands;
using Tauchplaetze.Core.Features.Terrain.Queries;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Features.WaterBodies.Commands;
using Tauchplaetze.Core.Features.WaterBodies.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Terrain;

/// <remarks>Story 007. Die Quelle ist ein Double: Seegrund 20 m unter dem Spiegel des Zürichsees, ohne swisstopo.</remarks>
public class TerrainTests(SqlServer sql) : SqlTest(sql)
{
    [SqlFact]
    public async Task Ein_neuer_Platz_am_See_bekommt_ein_Raster_und_ein_zweiter_Lauf_rechnet_nichts_neu()
    {
        // Arrange
        var (_, site) = await Prepare();

        // Act
        var backlog = await Query<GetTerrainBacklogQuery, int>(new GetTerrainBacklogQuery());
        var first = await Generate();
        var second = await Generate();

        // Assert
        Assert.Equal(1, backlog);
        Assert.Equal(new GenerateTerrainsResult(1, 1, 1), first);
        Assert.Equal(new GenerateTerrainsResult(0, 0, 0), second);
        var terrain = Assert.IsType<SiteTerrainGrid>((await Details(site)).Terrain);
        Assert.Equal(TerrainRules.Points * TerrainRules.Points * 2, Sql.TerrainFiles.Files[terrain.File!].Length);
    }

    [SqlFact]
    public async Task Verschiebt_die_Moderation_den_Platz_um_mehr_als_20_m_rechnet_der_Job_das_Raster_neu()
    {
        // Arrange
        var (admin, site) = await Prepare();
        await Generate();
        var before = (await Details(site)).Terrain!;

        // Act
        await Move(admin, site, 10);
        var afterSmallMove = await Generate();
        await Move(admin, site, 50);
        var afterLargeMove = await Generate();

        // Assert
        Assert.Equal(0, afterSmallMove.Checked);
        Assert.Equal(1, afterLargeMove.Ready);
        var after = (await Details(site)).Terrain!;
        Assert.NotEqual(before.North, after.North);
        Assert.Equal([after.File!], Sql.TerrainFiles.Files.Keys);
    }

    [SqlFact]
    public async Task Teilen_zwei_Plaetze_ein_Raster_bleibt_es_dem_einen_wenn_der_andere_verschoben_wird()
    {
        // Arrange
        var (admin, site) = await Prepare();
        var lake = (await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"))).Single(w => w.Slug == "zuerichsee").Id;
        var twin = (await Command<ProposeDiveSiteCommand, EditorialResult>(new ProposeDiveSiteCommand(admin, "Seehalde Nord", lake, 47.30, 8.58, "Meilen", "ZH", null))).DiveSiteId!.Value;
        await Generate();
        var shared = (await Details(twin)).Terrain!.File!;

        // Act
        await Move(admin, site, 50);
        await Generate();

        // Assert
        Assert.Equal(shared, (await Details(twin)).Terrain!.File);
        Assert.True(Sql.TerrainFiles.Files.ContainsKey(shared));
    }

    [SqlFact]
    public async Task Ein_neu_gerechnetes_gleiches_Raster_aendert_keine_Seite()
    {
        // Arrange
        var (admin, site) = await Prepare();
        await Generate();
        await Command<RecalculateTerrainCommand, bool>(new RecalculateTerrainCommand(admin, site));

        // Act
        var again = await Generate();

        // Assert
        Assert.Equal(new GenerateTerrainsResult(1, 1, 0), again);
    }

    [SqlFact]
    public async Task Nach_einem_Fehler_bleibt_das_bisherige_Raster_und_der_Job_versucht_es_erst_nach_einem_Tag_wieder()
    {
        // Arrange
        var (admin, site) = await Prepare();
        await Generate();
        var before = (await Details(site)).Terrain;
        await Command<RecalculateTerrainCommand, bool>(new RecalculateTerrainCommand(admin, site));
        Sql.Terrain.Failing = true;

        // Act
        var failed = await Generate();
        var sameDay = await Generate();
        Sql.Time.Now += TimeSpan.FromDays(1.1);
        var nextDay = await Generate();

        // Assert
        Assert.Equal((1, 0, 0, 0, 1), (failed.Checked, failed.Ready, failed.Changed, sameDay.Checked, nextDay.Checked));
        Assert.Equal(before, (await Details(site)).Terrain);
        Assert.Equal(TerrainStatus.Failed, (await Query<GetSiteTerrainStatusQuery, SiteTerrainStatus?>(new GetSiteTerrainStatusQuery(site)))!.Status);
    }

    [SqlFact]
    public async Task Scheitert_der_erste_Versuch_gilt_der_Platz_als_noch_nie_gerechnet()
    {
        // Arrange
        var (_, site) = await Prepare();
        Sql.Terrain.Failing = true;

        // Act
        var result = await Generate();

        // Assert
        Assert.Equal(new GenerateTerrainsResult(1, 0, 0), result);
        Assert.Null((await Details(site)).Terrain);
    }

    [SqlFact]
    public async Task Bringt_neu_rechnen_nach_einem_gescheiterten_ersten_Versuch_kein_Raster_aendert_sich_die_Seite()
    {
        // Arrange
        var (admin, site) = await Prepare();
        Sql.Terrain.Failing = true;
        await Generate();
        await Command<RecalculateTerrainCommand, bool>(new RecalculateTerrainCommand(admin, site));
        var duringRequest = (await Details(site)).Terrain;
        (Sql.Terrain.Failing, Sql.Terrain.Lake) = (false, null);

        // Act
        var result = await Generate();

        // Assert
        Assert.Null(duringRequest);
        Assert.Equal(new GenerateTerrainsResult(1, 0, 1), result);
        Assert.Null((await Details(site)).Terrain!.File);
    }

    [SqlFact]
    public async Task Ohne_Seegrund_von_swisstopo_gibt_es_kein_Raster_und_keinen_neuen_Versuch()
    {
        // Arrange
        var (_, site) = await Prepare();
        Sql.Terrain.Lake = null;

        // Act
        var first = await Generate();
        Sql.Time.Now += TimeSpan.FromDays(3);
        var later = await Query<GetTerrainBacklogQuery, int>(new GetTerrainBacklogQuery());

        // Assert
        Assert.Equal(new GenerateTerrainsResult(1, 0, 1), first);
        Assert.Equal(0, later);
        Assert.Null((await Details(site)).Terrain!.File);
    }

    private async Task<(string Admin, Guid Site)> Prepare()
    {
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admin = (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
        var lake = (await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"))).Single(w => w.Slug == "zuerichsee").Id;
        var result = await Command<ProposeDiveSiteCommand, EditorialResult>(new ProposeDiveSiteCommand(admin, "Seehalde", lake, 47.30, 8.58, "Meilen", "ZH", null));
        return (admin, result.DiveSiteId!.Value);
    }

    private Task<GenerateTerrainsResult> Generate() => Command<GenerateTerrainsCommand, GenerateTerrainsResult>(new GenerateTerrainsCommand());

    private async Task<DiveSiteDetails> Details(Guid site)
    {
        var slug = (await Query<GetDiveSiteForEditingQuery, DiveSiteForEditing?>(new GetDiveSiteForEditingQuery(site)))!.Content.Slug;
        return Assert.IsType<DiveSiteLookup.Found>(await Query<GetDiveSiteQuery, DiveSiteLookup>(new GetDiveSiteQuery(slug, "de"))).Site;
    }

    private async Task Move(string admin, Guid site, double metresNorth)
    {
        var edit = (await Query<GetDiveSiteForEditingQuery, DiveSiteForEditing?>(new GetDiveSiteForEditingQuery(site)))!;
        var moved = edit.Content with { Latitude = edit.Content.Latitude + metresNorth / 111_320 };
        await Command<ProposeChangeCommand, EditorialResult>(new ProposeChangeCommand(admin, site, edit.BaseNumber, moved, null));
    }
}
