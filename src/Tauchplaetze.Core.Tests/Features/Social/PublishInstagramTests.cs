using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Social.Commands;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Social;

public class PublishInstagramTests(SqlServer sql) : SqlTest(sql)
{
    private const string Instagram = "graph.instagram.com";

    private static readonly SocialTexts Texts = new(
        "de", "Bester Platz heute · {0}", "Ausblick · {0}", "{0} und {1}", "Wo tauchen wir?", "Wasser", "Sprungschicht", "Wind", "{0} Bft",
        "{0}–{1} m Sprungschicht", "nicht bestimmt", "durchmischt", "darunter oft klarer", "Wasser {0} · Sprungschicht {1}", "Foto: {0}",
        "Alle Plätze", "Ohne Gewähr", "{0}", "{0}: {1}, {2} – {3}", new Dictionary<Tauchplaetze.Core.Features.Forecasts.ReasonCode, string>());

    [SqlFact]
    public async Task Ein_zweiter_Lauf_am_selben_Tag_postet_die_Story_nicht_noch_einmal()
    {
        // Arrange
        await Sql.Arrange(db => Seed(db, 8.1m));
        Sql.Sources.Overrides[Instagram] = """{"id":"17890","user_id":"42","status_code":"FINISHED","access_token":"neu"}""";

        // Act
        var first = await Command<PublishInstagramCommand, PublishInstagramResult>(new PublishInstagramCommand(Texts));
        var second = await Command<PublishInstagramCommand, PublishInstagramResult>(new PublishInstagramCommand(Texts));

        // Assert
        Assert.Equal((1, 0), (first.Posted, second.Posted));
        var publish = Assert.Single(Sql.Sources.Posts, p => p.Url.EndsWith("/42/media_publish", StringComparison.Ordinal));
        Assert.Equal("creation_id=17890", publish.Body);
        Assert.Contains(Sql.Sources.Posts, p => p.Url.EndsWith("/42/media", StringComparison.Ordinal) && p.Body.Contains("media_type=STORIES", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Unter_Index_7_postet_der_Job_nichts()
    {
        // Arrange
        await Sql.Arrange(db => Seed(db, 6.9m));
        Sql.Sources.Overrides[Instagram] = """{"id":"17890","user_id":"42","status_code":"FINISHED"}""";

        // Act
        var result = await Command<PublishInstagramCommand, PublishInstagramResult>(new PublishInstagramCommand(Texts));

        // Assert
        Assert.Equal((0, 1), (result.Posted, result.Skipped));
        Assert.DoesNotContain(Sql.Sources.Posts, p => p.Url.Contains(Instagram, StringComparison.Ordinal));
    }

    private static Task Seed(TauchplaetzeDbContext db, decimal index)
    {
        var lake = new WaterBody { Slug = "zuerichsee", NameDe = "Zürichsee", WaterBodyType = WaterBodyType.Lake, Centroid = GeoPoints.Create(47.26, 8.68), IsActive = true };
        var site = new DiveSite { Id = Guid.CreateVersion7(), Slug = "riff-williams", Name = "Riff Williams", WaterBody = lake, Location = GeoPoints.Create(47.3, 8.6), Status = DiveSiteStatus.Published };
        db.DiveSites.Add(site);
        db.DailyForecasts.Add(new DailyForecast
        {
            DiveSiteId = site.Id, Date = new DateOnly(2026, 10, 17), DataLevel = 3, DiveIndex = index, ModelVersion = "rules-1.0",
            SurfaceTemperature = 12.4m, ThermoclineTop = 11m, ThermoclineBottom = 14m, WindBeaufort = 2,
        });
        return Task.CompletedTask;
    }
}
