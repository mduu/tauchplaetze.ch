using System.IO.Compression;

namespace Tauchplaetze.Web.Tests;

public class CompressionTests(WebApp app) : IClassFixture<WebApp>
{
    [Theory]
    [InlineData("/de/gewaesser")]
    [InlineData("/3d/2687400_1239200-ab12.bin")]
    public async Task Seiten_und_Hoehenraster_kommen_ueber_HTTPS_mit_Brotli_komprimiert(string path)
    {
        // Arrange
        using var browser = app.Browser();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.AcceptEncoding.ParseAdd("br, gzip");

        // Act
        using var response = await browser.SendAsync(request, TestContext.Current.CancellationToken);
        await using var body = new BrotliStream(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken), CompressionMode.Decompress);
        using var content = new MemoryStream();
        await body.CopyToAsync(content, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["br"], response.Content.Headers.ContentEncoding);
        Assert.True(content.Length > 0);
    }
}
