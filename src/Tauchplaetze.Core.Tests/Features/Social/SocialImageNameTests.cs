using Tauchplaetze.Core.Features.Social;
using Tauchplaetze.Core.Features.Social.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Social;

public class SocialImageNameTests
{
    [Theory]
    [InlineData("2026-12-19-story.jpg", true)]
    [InlineData("2026-12-19-susv-susv-0198c3a2.jpg", true)]
    [InlineData("news/waves-3d.png", false)]
    [InlineData("2026-12-19-story.png", false)]
    public async Task Fuer_Instagram_ist_nur_ein_Bild_eines_Posts_erreichbar_kein_Screenshot(string file, bool delivered)
    {
        // Arrange
        var images = new InMemorySocialImageStore();
        images.Saved[file] = [1];
        var handler = new GetSocialImageHandler(images);

        // Act
        var result = await handler.Handle(new GetSocialImageQuery(file), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(delivered, result is not null);
    }

    [Theory]
    [InlineData(SocialPostKind.Story, null)]
    [InlineData(SocialPostKind.Weekend, null)]
    [InlineData(SocialPostKind.Susv, "susv:0198c3a2-7b1e-7c4d-9a54-3f2b8d6e1a70")]
    [InlineData(SocialPostKind.Echolot, "site:0198c3a2-7b1e-7c4d-9a54-3f2b8d6e1a70")]
    [InlineData(SocialPostKind.Echolot, "news:waves-3d")]
    [InlineData(SocialPostKind.Echolot, "news:Neue Karte v1.2 (Zürich)")]
    public void Jeder_Name_eines_Bildes_fuer_Instagram_ist_abrufbar_auch_mit_Sonderzeichen_im_Bezug(SocialPostKind kind, string? subject)
    {
        // Act
        var name = SocialImageFiles.Name(new DateOnly(2026, 12, 19), kind, subject);

        // Assert
        Assert.True(SocialImageFiles.IsValidName(name));
    }
}
