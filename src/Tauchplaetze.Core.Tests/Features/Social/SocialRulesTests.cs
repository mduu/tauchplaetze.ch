using Tauchplaetze.Core.Features.Echolot;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.Social;

namespace Tauchplaetze.Core.Tests.Features.Social;

public class SocialRulesTests
{
    [Fact]
    public void Das_Echolot_nimmt_zuerst_Funktionen_dann_Plaetze_und_Fuellstationen_gemeinsam_je_die_aeltesten_und_nichts_Gepostetes()
    {
        // Arrange
        var today = new DateOnly(2026, 12, 20);
        var news = new[] { News("b", new DateOnly(2026, 12, 18)), News("a", new DateOnly(2026, 12, 10)) };
        var early = Guid.NewGuid();
        var late = Guid.NewGuid();
        var sites = new[] { new DescribedSiteRef(late, new DateTimeOffset(2026, 12, 12, 8, 0, 0, TimeSpan.Zero)), new DescribedSiteRef(early, new DateTimeOffset(2026, 12, 6, 8, 0, 0, TimeSpan.Zero)) };
        var station = Guid.NewGuid();
        var stations = new[] { new StationNews(station, "horgen", "Horgen", "Horgen", new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero), IsNew: true) };
        var posted = new HashSet<string>();

        // Act
        var order = new List<string>();
        while (SocialRules.EcholotNext(news, sites, stations, posted, today) is { } next)
        {
            order.Add(next.Subject);
            posted.Add(next.Subject);
        }

        // Assert
        Assert.Equal(["news:a", "news:b", $"site:{early}", $"station:{station}", $"site:{late}"], order);
    }

    [Fact]
    public void Das_Echolot_laesst_Eintraege_ohne_id_ausgeschlossene_zukuenftige_zu_alte_und_Plaetze_vor_dem_Start_weg()
    {
        // Arrange
        var today = new DateOnly(2027, 1, 10);
        var news = new[]
        {
            News(null, new DateOnly(2027, 1, 5)),
            News("aus", new DateOnly(2027, 1, 5)) with { Instagram = false },
            News("morgen", new DateOnly(2027, 1, 11)),
            News("alt", new DateOnly(2026, 11, 10)),
        };
        var sites = new[] { new DescribedSiteRef(Guid.NewGuid(), new DateTimeOffset(2026, 12, 4, 22, 0, 0, TimeSpan.Zero)) };
        var stations = new[] { new StationNews(Guid.NewGuid(), "alt", "Alt", null, new DateTimeOffset(2026, 11, 10, 8, 0, 0, TimeSpan.Zero), IsNew: false) };

        // Act
        var next = SocialRules.EcholotNext(news, sites, stations, new HashSet<string>(), today);

        // Assert
        Assert.Null(next);
    }

    [Theory]
    [InlineData("Steile Wand mit Blöcken. Einstieg beim Hafen.", "Steile Wand mit Blöcken.")]
    [InlineData("# Unter Wasser\n\n- Punkt\n\n**Steile** Wand ab _5 m_! Dann mehr.", "Steile Wand ab 5 m!")]
    [InlineData("Ohne Punkt am Ende", "Ohne Punkt am Ende")]
    [InlineData("# Nur Titel", null)]
    [InlineData("Ab ca. 12 m eine Steilwand mit Blöcken. Dann mehr.", "Ab ca. 12 m eine Steilwand mit Blöcken.")]
    [InlineData("Ab dem 5. Mai bei St. Gallen ein [Riff](https://x.ch) mit Hechten. Dann.", "Ab dem 5. Mai bei St. Gallen ein Riff mit Hechten.")]
    [InlineData("Viele Fische, z. B. Hechte und Felchen am Hang. Dann mehr.", "Viele Fische, z. B. Hechte und Felchen am Hang.")]
    public void Der_Teaser_ist_der_erste_Satz_des_ersten_Absatzes_ohne_Markdown(string markdown, string? expected)
    {
        // Act
        var teaser = SocialRules.Teaser(markdown);

        // Assert
        Assert.Equal(expected, teaser);
    }

    [Fact]
    public void Ein_zu_langer_erster_Satz_endet_am_letzten_ganzen_Wort_mit_Auslassung()
    {
        // Arrange
        var markdown = string.Join(' ', Enumerable.Repeat("Felswand", 40)) + ".";

        // Act
        var teaser = SocialRules.Teaser(markdown)!;

        // Assert
        Assert.EndsWith("Felswand …", teaser, StringComparison.Ordinal);
        Assert.True(teaser.Length <= 222);
    }

    [Theory]
    [InlineData(12, 8, 16, 59, false)]
    [InlineData(12, 8, 17, 0, true)]
    [InlineData(10, 17, 15, 59, false)]
    [InlineData(10, 17, 16, 0, true)]
    public void Ab_18_Uhr_Schweizer_Zeit_ist_Abend_im_Winter_und_im_Sommer(int month, int day, int hourUtc, int minute, bool evening)
    {
        // Act
        var result = SocialRules.IsEvening(new DateTimeOffset(2026, month, day, hourUtc, minute, 0, TimeSpan.Zero));

        // Assert
        Assert.Equal(evening, result);
    }

    private static NewsItem News(string? id, DateOnly date) =>
        new(date, new Dictionary<string, NewsText> { ["de"] = new("Titel", "Text") }, id);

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
