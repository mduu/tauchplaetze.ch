using Tauchplaetze.Core.Features.Media.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Media;

public class PublicFileNameTests
{
    [Theory]
    [InlineData("960.webp", true)]
    [InlineData("original.jpg", false)]
    [InlineData("9600.webp", false)]
    [InlineData("0960.webp", false)]
    [InlineData("../960.webp", false)]
    public async Task Oeffentlich_ist_nur_eine_Bildgroesse_nie_das_Original(string file, bool delivered)
    {
        // Arrange
        var id = Guid.NewGuid();
        var store = new InMemoryMediaStore();
        store.Public[$"{id}/{file}"] = [1];
        var handler = new GetPublicMediaFileHandler(store);

        // Act
        var result = await handler.Handle(new GetPublicMediaFileQuery(id, file), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(delivered, result is not null);
    }
}
