using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.Features.Media.Queries;
using Tauchplaetze.Web.CrossCutting.RateLimiting;

namespace Tauchplaetze.Web.Tests;

public class PublicFileTests
{
    private const string Photo = "/media/0198c3a2-7b1e-7c4d-9a54-3f2b8d6e1a70/960.webp";

    private const string Terrain = "/3d/2687400_1239200-ab12.bin";

    private const string SocialImage = "/social/2026-12-19-story.jpg";

    private const string TinyDailyBudget = "0.000001";

    [Fact]
    public async Task Ist_das_Tagesbudget_aufgebraucht_antwortet_ein_Foto_mit_503_und_die_App_liest_es_nicht()
    {
        // Arrange
        await using var app = new WebApp();
        var reads = 0;
        app.PublicMediaFile.Answer = _ =>
        {
            reads++;
            return new MediaFile(new byte[2000], "image/webp");
        };
        using var browser = app.WithWebHostBuilder(host => host.UseSetting("Media:Delivery:DailyBudgetGb", TinyDailyBudget)).CreateClient();

        // Act
        using var first = await browser.GetAsync(Photo, TestContext.Current.CancellationToken);
        using var second = await browser.GetAsync(Photo, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, second.StatusCode);
        Assert.Empty(await second.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task Ein_Bild_fuer_Instagram_kommt_auch_mit_aufgebrauchtem_Tagesbudget()
    {
        // Arrange
        await using var app = new WebApp();
        app.PublicMediaFile.Answer = _ => new MediaFile(new byte[2000], "image/webp");
        app.SocialImage.Answer = _ => new byte[2000];
        using var browser = app.WithWebHostBuilder(host => host.UseSetting("Media:Delivery:DailyBudgetGb", TinyDailyBudget)).CreateClient();
        using var photo = await browser.GetAsync(Photo, TestContext.Current.CancellationToken);

        // Act
        using var image = await browser.GetAsync(SocialImage, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
    }

    [Fact]
    public async Task Ein_HEAD_verbraucht_kein_Tagesbudget()
    {
        // Arrange
        await using var app = new WebApp();
        app.PublicMediaFile.Answer = _ => new MediaFile(new byte[2000], "image/webp");
        using var browser = app.WithWebHostBuilder(host => host.UseSetting("Media:Delivery:DailyBudgetGb", TinyDailyBudget)).CreateClient();
        using var head = await browser.SendAsync(new HttpRequestMessage(HttpMethod.Head, Photo), TestContext.Current.CancellationToken);

        // Act
        using var photo = await browser.GetAsync(Photo, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, head.StatusCode);
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
    }

    [Fact]
    public void Um_Mitternacht_UTC_beginnt_das_Tagesbudget_neu()
    {
        // Arrange
        var clock = new Clock(new DateTimeOffset(2026, 12, 19, 23, 59, 0, TimeSpan.Zero));
        var budget = new PublicFileBudget(Options.Create(new PublicFileOptions { DailyBudgetGb = 0.000001 }), clock, NullLogger<PublicFileBudget>.Instance);
        budget.Charge(2000);
        var beforeMidnight = budget.HasRoom();
        clock.Now = clock.Now.AddMinutes(2);

        // Act
        var afterMidnight = budget.HasRoom();

        // Assert
        Assert.False(beforeMidnight);
        Assert.True(afterMidnight);
    }

    [Theory]
    [InlineData(Photo)]
    [InlineData(Terrain)]
    [InlineData(SocialImage)]
    public async Task Ueber_der_Anzahl_pro_Client_antworten_Fotos_Hoehenraster_und_Bilder_fuer_Instagram_mit_429(string path)
    {
        // Arrange
        await using var app = new WebApp();
        app.PublicMediaFile.Answer = _ => new MediaFile(new byte[8], "image/webp");
        app.SocialImage.Answer = _ => new byte[8];
        using var browser = app.WithWebHostBuilder(host => host
            .UseSetting("Media:Delivery:Burst", "1")
            .UseSetting("Media:Delivery:PerMinute", "1")
            .UseSetting("Media:Delivery:SocialPerHour", "1")).CreateClient();

        // Act
        using var first = await browser.GetAsync(path, TestContext.Current.CancellationToken);
        using var second = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
