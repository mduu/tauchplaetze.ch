using Tauchplaetze.Core.Features.Terrain.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Terrain;

public class TerrainFileTests
{
    private const string File = "2687400_1239200-0a1b2c3d4e.bin";

    [Theory]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15", true)]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", false)]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) Safari/604.1 tauchplaetze-screenshots", true)]
    [InlineData("curl/8.7.1", false)]
    [InlineData("", false)]
    public async Task Ein_Hoehenraster_bekommen_Besucher_und_die_Screenshots_der_CI_ein_Bot_nie(string userAgent, bool delivered)
    {
        // Arrange
        var store = new InMemoryTerrainStore();
        store.Files[File] = [1, 2];
        var handler = new GetTerrainFileHandler(store);

        // Act
        var result = await handler.Handle(new GetTerrainFileQuery(File, userAgent), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(delivered, result is not null);
    }
}
