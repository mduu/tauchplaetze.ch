using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Susv;

namespace Tauchplaetze.Core.Tests.Features.Susv;

public class SusvRulesTests
{
    [Fact]
    public void Was_eine_Platzseite_zeigt_liegt_immer_im_Daten_Cache_der_sichtbaren_Eintraege()
    {
        // Arrange
        var shown = SusvRules.Shown.Compile();
        var restriction = SusvRules.ShownRestriction.Compile();
        var project = SusvRules.ShownProject.Compile();
        var entries =
            from topic in Enum.GetValues<SusvTopic>()
            from status in Enum.GetValues<SusvReviewStatus>()
            from removed in new DateTimeOffset?[] { null, DateTimeOffset.UnixEpoch }
            from notice in Enum.GetValues<NoticeKind>().Select(k => (NoticeKind?)k).Append(null)
            select new SusvEntry { Location = GeoPoints.Create(47.28, 8.6), ContentHash = "x", Topic = topic, ReviewStatus = status, RemovedAt = removed, NoticeKind = notice };

        // Act
        var outside = entries.Where(e => (restriction(e) || project(e)) && !shown(e)).ToList();

        // Assert
        Assert.Empty(outside);
    }
}
