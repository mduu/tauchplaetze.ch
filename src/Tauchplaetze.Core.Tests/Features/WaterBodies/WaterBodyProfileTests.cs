using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Features.WaterBodies.Commands;
using Tauchplaetze.Core.Features.WaterBodies.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.WaterBodies;

public class WaterBodyProfileTests(SqlServer sql) : SqlTest(sql)
{
    [SqlFact]
    public async Task Der_Steckbrief_zeigt_die_Fakten_aus_dem_Seed_in_der_Sprache_der_Seite()
    {
        // Arrange
        await Seed();

        // Act
        var water = await Query<GetWaterBodyQuery, WaterBodyDetails?>(new GetWaterBodyQuery("zuerichsee", "fr"));

        // Assert
        var facts = water!.Profile!.Facts;
        Assert.Equal(136, facts.MaxDepth);
        Assert.Contains("Linth", facts.Inflows!.Select(r => r.In("fr")));
        Assert.Equal("https://fr.wikipedia.org/wiki/Lac_de_Zurich", facts.WikipediaUrl("fr"));
        Assert.Equal(406, water.Profile.Elevation);
        Assert.False(facts.Reservoir);
    }

    [SqlFact]
    public async Task Die_Moderation_pflegt_Grund_und_bekannt_fuer_und_ohne_Uebersetzung_gilt_Deutsch()
    {
        // Arrange
        await Seed();
        var admin = await Admin();
        var id = (await Query<GetWaterBodyQuery, WaterBodyDetails?>(new GetWaterBodyQuery("zuerichsee", "de")))!.Id;

        // Act
        var result = await Command<UpdateWaterBodyProfileCommand, UpdateWaterBodyProfileResult>(
            new UpdateWaterBodyProfileCommand(admin, id, WaterBodyBottom.Wall | WaterBodyBottom.Mud, "  Wracks und Steilwände.  ", " ", null, null));
        var italian = await Query<GetWaterBodyQuery, WaterBodyDetails?>(new GetWaterBodyQuery("zuerichsee", "it"));

        // Assert
        Assert.Equal(UpdateWaterBodyProfileResult.Saved, result);
        Assert.Equal(WaterBodyBottom.Wall | WaterBodyBottom.Mud, italian!.Profile!.Bottom);
        Assert.Equal("Wracks und Steilwände.", italian.Profile.KnownFor);
        Assert.Null(italian.Profile.KnownForEn);
    }

    [SqlFact]
    public async Task Ohne_Moderation_und_mit_zu_langem_Text_speichert_der_Steckbrief_nichts()
    {
        // Arrange
        await Seed();
        var admin = await Admin();
        var id = (await Query<GetWaterBodyQuery, WaterBodyDetails?>(new GetWaterBodyQuery("zuerichsee", "de")))!.Id;
        var member = await RegisterConfirmed("taucher@example.org", "Taucher");

        // Act
        var notAllowed = await Command<UpdateWaterBodyProfileCommand, UpdateWaterBodyProfileResult>(new UpdateWaterBodyProfileCommand(member, id, WaterBodyBottom.Flat, "Text", null, null, null));
        var tooLong = await Command<UpdateWaterBodyProfileCommand, UpdateWaterBodyProfileResult>(
            new UpdateWaterBodyProfileCommand(admin, id, WaterBodyBottom.Flat, new string('a', WaterBodyProfileRules.KnownForLength + 1), null, null, null));
        var water = await Query<GetWaterBodyQuery, WaterBodyDetails?>(new GetWaterBodyQuery("zuerichsee", "de"));

        // Assert
        Assert.Equal((UpdateWaterBodyProfileResult.NotAllowed, UpdateWaterBodyProfileResult.TooLong), (notAllowed, tooLong));
        Assert.Equal(WaterBodyBottom.None, water!.Profile!.Bottom);
        Assert.Null(water.Profile.KnownFor);
    }

    private Task<SeedWaterBodiesResult> Seed() => Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());

    private async Task<string> Admin() =>
        (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
}
