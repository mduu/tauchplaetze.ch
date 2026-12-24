using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Features.WaterBodies.Commands;
using Tauchplaetze.Core.Features.WaterBodies.Queries;
using Tauchplaetze.Core.Tests.Features.Forecasts;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.WaterBodies;

public class SeedWaterBodiesTests(SqlServer sql) : SqlTest(sql)
{
    [SqlFact]
    public async Task Der_Seed_legt_die_Gewaesser_an_und_ein_zweiter_Lauf_aendert_nichts()
    {
        // Act
        var first = await Seed();
        var second = await Seed();

        // Assert
        Assert.Equal(0, second.Added);
        var waterBodies = await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"));
        Assert.Equal(first.Added, waterBodies.Count);
        Assert.Subset(waterBodies.Select(w => w.Name).ToHashSet(), new HashSet<string> { "Rhein", "Zugersee", "Zürichsee" });
        Assert.Equal(WaterBodyType.River, waterBodies.Single(w => w.Slug == "rhein").Type);
    }

    [SqlFact]
    public async Task Der_Seed_entfernt_eine_ausgemusterte_Station_und_setzt_die_Muendung_bestehender_Zufluesse()
    {
        // Arrange: ein Stand von vor rules-1.5, mit dem Aabach am Hallwilersee ohne Mündung der Linth und mit einer falschen Mündung der Kander.
        await Seed();
        await Sql.Arrange(async db =>
        {
            var hallwilersee = await db.WaterBodies.Include(w => w.HydroStations).SingleAsync(w => w.Slug == "hallwilersee");
            hallwilersee.HydroStations.Add(new WaterBodyHydroStation { StationId = "2416", Name = "Aabach – Hitzkirch, Richensee", Role = HydroStationRole.Inflow });
            var linth = await db.Set<WaterBodyHydroStation>().SingleAsync(s => s.StationId == "2104");
            linth.Mouth = null;
            var kander = await db.Set<WaterBodyHydroStation>().SingleAsync(s => s.StationId == "2646");
            kander.Mouth = GeoPoints.Create(46.693, 7.665);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        // Act
        await Seed();

        // Assert
        await Sql.Arrange(async db =>
        {
            Assert.False(await db.Set<WaterBodyHydroStation>().AnyAsync(s => s.StationId == "2416"));
            Assert.NotNull((await db.Set<WaterBodyHydroStation>().SingleAsync(s => s.StationId == "2104")).Mouth);
            var kander = (await db.Set<WaterBodyHydroStation>().SingleAsync(s => s.StationId == "2646")).Mouth!;
            Assert.Equal((46.7171, 7.64), (kander.Y, kander.X));
        });
    }

    [Fact]
    public void Jeder_Schluessel_fuer_Alplakes_im_Seed_steht_im_Angebot_von_Alplakes()
    {
        // Arrange
        using var seed = JsonDocument.Parse(SeedJson());
        var models3d = Names(TestData.Read("alplakes", "metadata-3d-20261019.json"));
        var simstrat = Names(TestData.Read("alplakes", "metadata-1d-20261019.json"));
        using var remoteSensing = JsonDocument.Parse(TestData.Read("alplakes", "metadata-remotesensing-20261019.json"));

        // Act
        var unknown = seed.RootElement.EnumerateArray()
            .SelectMany(w => Problems(w, models3d, simstrat, remoteSensing.RootElement))
            .ToList();

        // Assert
        Assert.Empty(unknown);
    }

    [Fact]
    public void Die_Fakten_im_Seed_sind_plausibel()
    {
        // Arrange
        using var seed = JsonDocument.Parse(SeedJson());

        // Act
        var implausible = seed.RootElement.EnumerateArray()
            .Where(w => w.TryGetProperty("facts", out _))
            .Where(w => !Plausible(w))
            .Select(w => w.GetProperty("slug").GetString())
            .ToList();

        // Assert
        Assert.Empty(implausible);
    }

    /// <remarks>Grenzen der Schweiz: Genfersee 581 km², Lago Maggiore 372 m tief. Ein Bergsee ab 1000 m ist kleiner als 10 km².</remarks>
    private static bool Plausible(JsonElement waterBody)
    {
        var facts = waterBody.GetProperty("facts");
        var area = facts.TryGetProperty("areaKm2", out var a) ? a.GetDecimal() : (decimal?)null;
        var depth = facts.TryGetProperty("maxDepth", out var d) ? d.GetInt32() : (int?)null;
        var elevation = waterBody.TryGetProperty("elevation", out var e) ? e.GetInt32() : (int?)null;
        return area is null or (> 0 and <= 600)
            && depth is null or (> 0 and <= 400)
            && !(elevation >= 1000 && area >= 10);
    }

    private static IEnumerable<string> Problems(JsonElement waterBody, HashSet<string> models3d, HashSet<string> simstrat, JsonElement remoteSensing)
    {
        var slug = waterBody.GetProperty("slug").GetString();
        var lake = Text(waterBody, "alplakesLakeKey");
        if (lake is not null && !remoteSensing.TryGetProperty(lake, out _))
        {
            yield return $"{slug}: Satellit {lake}";
        }

        if (Text(waterBody, "alplakesModel3d") is { } model && !models3d.Contains($"{model}/{lake}"))
        {
            yield return $"{slug}: 3D {model}/{lake}";
        }

        if (Text(waterBody, "alplakesSimstratKey") is { } key && !simstrat.Contains($"simstrat/{key}"))
        {
            yield return $"{slug}: Simstrat {key}";
        }
    }

    private static HashSet<string> Names(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateArray()
            .SelectMany(m => m.GetProperty("lakes").EnumerateArray().Select(l => $"{m.GetProperty("model").GetString()}/{l.GetProperty("name").GetString()}"))
            .ToHashSet();
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string SeedJson()
    {
        using var stream = typeof(SeedWaterBodiesCommand).Assembly.GetManifestResourceStream("Tauchplaetze.Core.Features.WaterBodies.Seed.water-bodies.json")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private Task<SeedWaterBodiesResult> Seed() =>
        Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
}
