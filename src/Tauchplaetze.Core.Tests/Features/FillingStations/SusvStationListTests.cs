using Tauchplaetze.Core.Features.FillingStations.Sources;

namespace Tauchplaetze.Core.Tests.Features.FillingStations;

public class SusvStationListTests
{
    private static readonly Uri Base = new("https://susv.ch/");

    [Fact]
    public void Ein_zu_langer_Titel_wird_gekuerzt_und_ein_Link_auf_eine_fremde_Domain_mit_gleicher_Endung_faellt_weg()
    {
        // Arrange
        var title = string.Join(' ', Enumerable.Repeat("Füllstation", 30));
        var json = $$$"""
            {"content":{"entries":[
              {"id":1,"title":"{{{title}}}","lat":"47.1","lng":"8.5","detailUrl":"/de/lang/"},
              {"id":2,"title":"Ähnliche Domain","lat":"47.1","lng":"8.5","detailUrl":"https://boesesusv.ch/z/"}
            ]}}
            """;

        // Act
        var list = SusvStationList.Parse(json, Base);

        // Assert
        var station = Assert.Single(list.Stations);
        Assert.InRange(station.Title.Length, 1, 200);
        Assert.Equal(1, list.Skipped);
    }
}
