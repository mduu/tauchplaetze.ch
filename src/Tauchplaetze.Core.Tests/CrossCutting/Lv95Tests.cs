using Tauchplaetze.Core.CrossCutting.Geo;

namespace Tauchplaetze.Core.Tests.CrossCutting;

public class Lv95Tests
{
    [Fact]
    public void Der_Kontrollpunkt_von_swisstopo_liegt_auf_einen_Meter_genau_und_zurueck_am_selben_Ort()
    {
        // Arrange
        const double latitude = 46 + 2 / 60.0 + 38.87 / 3600;
        const double longitude = 8 + 43 / 60.0 + 49.79 / 3600;

        // Act
        var (east, north) = Lv95.FromWgs84(latitude, longitude);
        var (backLatitude, backLongitude) = Lv95.ToWgs84(east, north);

        // Assert
        Assert.InRange(east, 2_699_999, 2_700_001);
        Assert.InRange(north, 1_099_999, 1_100_001);
        Assert.Equal(latitude, backLatitude, 0.00002);
        Assert.Equal(longitude, backLongitude, 0.00002);
    }
}
