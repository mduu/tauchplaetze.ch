using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Tauchplaetze.Web.Tests;

public partial class SecurityHeaderTests(WebApp app) : IClassFixture<WebApp>
{
    [Theory]
    [InlineData("/de")]
    [InlineData("/de/account/sign-in")]
    [InlineData("/gibt-es-nicht")]
    public async Task Jede_Antwort_verbietet_Framing_und_Sniffing_und_kuerzt_den_Referrer(string path)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
        Assert.Contains("geolocation=(self)", response.Headers.GetValues("Permissions-Policy").Single(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/de")]
    [InlineData("/de/account/sign-in")]
    [InlineData("/gibt-es-nicht")]
    public async Task Skripte_laufen_nur_aus_eigenen_Dateien_und_inline_nur_die_Import_Map(string path)
    {
        // Arrange
        using var browser = app.Browser();

        // Act
        using var response = await browser.GetAsync(path, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        var importMap = Assert.Single(ImportMap().Matches(html)).Groups[1].Value;
        var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(importMap)));
        var policy = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains($"script-src 'self' 'sha256-{hash}';", policy, StringComparison.Ordinal);
    }

    [GeneratedRegex("<script type=\"importmap\">(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex ImportMap();
}
