using Tauchplaetze.Core.Features.Echolot;
using Tauchplaetze.Core.Features.Social;

namespace Tauchplaetze.Core.Tests.Features.Echolot;

public class EcholotNewsTests
{
    [Fact]
    public void Jede_Neuigkeit_ab_dem_Start_von_Story_010_hat_eine_eindeutige_kurze_id()
    {
        // Act
        var news = EcholotNews.All;

        // Assert
        Assert.All(news.Where(n => n.Date >= SocialRules.EcholotStart), n => Assert.False(string.IsNullOrWhiteSpace(n.Id), $"{n.Date}: id fehlt"));
        var ids = news.Select(n => n.Id).OfType<string>().ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.Matches("^[a-z0-9-]{1,60}$", id));
        Assert.All(news.Where(n => n.Screenshot is not null), n => Assert.NotNull(n.Id));
    }
}
