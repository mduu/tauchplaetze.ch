using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Forecasts;

/// <remarks>Die Uhr steht auf dem 17.10.2026.</remarks>
public class WaterBodyOutlookTests(SqlServer sql) : SqlTest(sql)
{
    private static readonly DateOnly Today = new(2026, 10, 17);

    [SqlFact]
    public async Task Der_Ausblick_zeigt_den_Median_der_oeffentlichen_Plaetze_ab_heute_nur_an_Tagen_mit_Index()
    {
        // Arrange
        var lakeId = 0;
        await Sql.Arrange(db =>
        {
            var lake = Water("see");
            var other = Water("anderer-see");
            var a = Site(db, lake, DiveSiteStatus.Published);
            var siteB = Site(db, lake, DiveSiteStatus.Published);
            var c = Site(db, lake, DiveSiteStatus.Published);
            var draft = Site(db, lake, DiveSiteStatus.Draft);
            var elsewhere = Site(db, other, DiveSiteStatus.Published);
            Forecast(db, a, Today.AddDays(-1), 9.0m);
            Forecast(db, a, Today, 4.0m, "Windy,TurbidAfterRain");
            Forecast(db, siteB, Today, 5.0m, "Windy");
            Forecast(db, c, Today, 6.0m, "CalmLake");
            Forecast(db, draft, Today, 9.9m);
            Forecast(db, elsewhere, Today, 1.0m);
            Forecast(db, a, Today.AddDays(1), null);
            Forecast(db, a, Today.AddDays(2), 6.0m, "CalmLake");
            Forecast(db, siteB, Today.AddDays(2), 7.0m, "TurbidAfterRain");
            return Task.CompletedTask;
        });
        await Sql.Arrange(db =>
        {
            lakeId = db.WaterBodies.Single(w => w.Slug == "see").Id;
            return Task.CompletedTask;
        });

        // Act
        var outlook = await Query<GetWaterBodyOutlookQuery, WaterBodyOutlook>(new GetWaterBodyOutlookQuery(lakeId));

        // Assert
        Assert.Equal([(Today, 5.0m, 3), (Today.AddDays(2), 6.5m, 2)], outlook.Days.Select(d => (d.Date, d.MedianIndex, d.Sites)));
        Assert.Equal([ReasonCode.Windy, ReasonCode.CalmLake], outlook.Days.Select(d => d.Reason));
        Assert.Equal(OutlookTrend.Better, outlook.Trend);
    }

    private static WaterBody Water(string slug) =>
        new() { Slug = slug, NameDe = slug, WaterBodyType = WaterBodyType.Lake, Centroid = GeoPoints.Create(47.28, 8.6), IsActive = true };

    private static DiveSite Site(TauchplaetzeDbContext db, WaterBody water, DiveSiteStatus status)
    {
        var id = Guid.CreateVersion7();
        var site = new DiveSite { Id = id, Slug = id.ToString("N"), Name = "Platz", WaterBody = water, Location = GeoPoints.Create(47.28, 8.6), Status = status };
        db.DiveSites.Add(site);
        return site;
    }

    private static void Forecast(TauchplaetzeDbContext db, DiveSite site, DateOnly date, decimal? index, string reasons = "") =>
        db.DailyForecasts.Add(new DailyForecast { DiveSiteId = site.Id, Date = date, DataLevel = 3, DiveIndex = index, ModelVersion = "rules-1.3", ReasonCodes = reasons });
}
