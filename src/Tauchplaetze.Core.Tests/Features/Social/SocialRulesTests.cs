using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.Social;

namespace Tauchplaetze.Core.Tests.Features.Social;

public class SocialRulesTests
{
    private static readonly DateOnly Saturday = new(2026, 10, 17);
    private static readonly DateOnly Sunday = new(2026, 10, 18);

    [Theory]
    [InlineData(7.0, true)]
    [InlineData(6.9, false)]
    public void Die_Story_zeigt_den_besten_Platz_nur_ab_Index_7(double index, bool posted)
    {
        // Arrange
        var day = Day(Saturday, Site("a", (decimal)index));

        // Act
        var pick = SocialRules.StoryPick(day);

        // Assert
        Assert.Equal(posted, pick is not null);
    }

    [Fact]
    public void Der_Ausblick_zeigt_die_drei_besten_Plaetze_ab_7_jeden_nur_einmal_an_seinem_besseren_Tag()
    {
        // Arrange
        var saturday = Day(Saturday, Site("a", 8.6m), Site("b", 7.4m), Site("c", 6.8m));
        var sunday = Day(Sunday, Site("b", 8.1m), Site("d", 7.9m), Site("e", 7.1m), Site("a", 7.0m));

        // Act
        var picks = SocialRules.WeekendPicks([saturday, sunday]);

        // Assert
        Assert.Equal([("a", Saturday), ("b", Sunday), ("d", Sunday)], picks.Select(p => (p.Site.Slug, p.Date)));
    }

    [Fact]
    public void Ohne_Platz_ab_7_gibt_es_keinen_Ausblick()
    {
        // Arrange
        var saturday = Day(Saturday, Site("a", 6.9m));

        // Act
        var picks = SocialRules.WeekendPicks([saturday]);

        // Assert
        Assert.Empty(picks);
    }

    private static BestSites Day(DateOnly date, params RankedSite[] ranking) => new(date, [date], ranking);

    private static RankedSite Site(string slug, decimal index) =>
        new(slug, slug, null, "See", index, 3, null, null, null, null, null, [], null);
}
