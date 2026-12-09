using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Analytics.Commands;

namespace Tauchplaetze.Web.Tests;

/// <remarks>Story 011, «Wie gezählt wird»: Die Middleware sieht Seiten mit dem Status nach dem Rendern und den ursprünglichen Pfad eines 404.</remarks>
public class UsageCountingTests(WebApp app) : IClassFixture<WebApp>
{
    private const string Browser = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    [Fact]
    public async Task Seiten_und_404_zaehlen_mit_Status_und_urspruenglichem_Pfad_HEAD_und_Dateien_nicht()
    {
        // Arrange
        var recorded = new ConcurrentQueue<RecordPageRequestCommand>();
        using var counted = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<ICommandHandler<RecordPageRequestCommand, Unit>>(new FakeQuery<RecordPageRequestCommand, Unit>(command =>
            {
                recorded.Enqueue(command);
                return Unit.Value;
            })))));
        using var browser = counted.CreateClient(new() { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        browser.DefaultRequestHeaders.UserAgent.ParseAdd(Browser);
        browser.DefaultRequestHeaders.Accept.ParseAdd("text/html");
        var ct = TestContext.Current.CancellationToken;

        // Act
        var page = await browser.GetAsync("/de/echolot?utm_source=instagram", ct);
        var missing = await browser.GetAsync("/de/tauchplaetze/gibt-es-nicht", ct);
        await browser.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/de/echolot"), ct);
        await browser.GetAsync("/robots.txt", ct);

        // Assert
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.NotFound), (page.StatusCode, missing.StatusCode));
        Assert.Equal(
            [("/de/echolot", 200, "instagram"), ("/de/tauchplaetze/gibt-es-nicht", 404, "")],
            recorded.Select(c => (c.Request.Path, c.Request.StatusCode, c.Request.UtmSource ?? "")));
        Assert.All(recorded, c => Assert.True(c.Request.AcceptsHtml));
    }

    [Fact]
    public async Task Treffer_aus_dem_Output_Cache_zaehlen_auch()
    {
        // Arrange
        var recorded = new ConcurrentQueue<RecordPageRequestCommand>();
        using var cached = app.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?> { ["OutputCache:Minutes"] = "60" }));
            builder.ConfigureTestServices(services =>
                services.Replace(ServiceDescriptor.Singleton<ICommandHandler<RecordPageRequestCommand, Unit>>(new FakeQuery<RecordPageRequestCommand, Unit>(command =>
                {
                    recorded.Enqueue(command);
                    return Unit.Value;
                }))));
        });
        using var browser = cached.CreateClient(new() { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        browser.DefaultRequestHeaders.UserAgent.ParseAdd(Browser);
        browser.DefaultRequestHeaders.Accept.ParseAdd("text/html");
        var ct = TestContext.Current.CancellationToken;

        // Act
        var first = await browser.GetAsync("/de/echolot", ct);
        var second = await browser.GetAsync("/de/echolot", ct);

        // Assert
        Assert.Equal((false, true), (first.Headers.Age is not null, second.Headers.Age is not null));
        Assert.Equal(2, recorded.Count(c => c.Request.Path == "/de/echolot"));
    }

    [Fact]
    public async Task Ein_Fehler_beim_Zaehlen_stoert_die_Antwort_nicht()
    {
        // Arrange
        using var failing = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<ICommandHandler<RecordPageRequestCommand, Unit>>(
                new FakeQuery<RecordPageRequestCommand, Unit>(_ => throw new InvalidOperationException("Zählung kaputt"))))));
        using var browser = failing.CreateClient(new() { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        browser.DefaultRequestHeaders.UserAgent.ParseAdd(Browser);
        browser.DefaultRequestHeaders.Accept.ParseAdd("text/html");
        var ct = TestContext.Current.CancellationToken;

        // Act
        var page = await browser.GetAsync("/de/echolot", ct);
        var body = await page.Content.ReadAsStringAsync(ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("</html>", body);
    }
}
