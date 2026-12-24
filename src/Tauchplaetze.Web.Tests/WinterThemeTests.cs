using System.Globalization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Tauchplaetze.Web.Tests;

public class WinterThemeTests(WebApp app) : IClassFixture<WebApp>
{
    [Theory]
    [InlineData("2027-02-28T22:59:59Z", true)]
    [InlineData("2027-02-28T23:00:00Z", false)]
    [InlineData("2027-11-30T22:59:59Z", false)]
    [InlineData("2027-11-30T23:00:00Z", true)]
    [InlineData("2028-02-29T12:00:00Z", true)]
    public async Task Das_Wintertheme_gilt_jedes_Jahr_vom_1_Dezember_bis_Ende_Februar_Schweizer_Zeit(string now, bool winter)
    {
        // Arrange
        var clock = new Clock(DateTimeOffset.Parse(now, CultureInfo.InvariantCulture));
        using var factory = app.WithWebHostBuilder(host => host.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var browser = factory.CreateClient();

        // Act
        var html = await browser.GetStringAsync("/de", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(winter, html.Contains("logo-winter", StringComparison.Ordinal));
        Assert.Equal(winter, html.Contains("snowfall", StringComparison.Ordinal));
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
