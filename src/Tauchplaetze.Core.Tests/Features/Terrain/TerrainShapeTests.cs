using Tauchplaetze.Core.Features.Terrain;

namespace Tauchplaetze.Core.Tests.Features.Terrain;

public class TerrainShapeTests
{
    [Fact]
    public void Eine_Wand_hat_steilen_Grund_und_30_m_Tiefe_im_Abstand_vom_Platz()
    {
        // Arrange
        var file = Slope(distanceTo30: 15);

        // Act
        var shape = TerrainShape.Of(file);

        // Assert
        Assert.NotNull(shape);
        Assert.Equal(15, shape.DistanceTo30);
        Assert.Equal(1.0, shape.SteepShare);
    }

    [Fact]
    public void Flacher_Grund_ist_nicht_steil_und_erreicht_keine_30_m()
    {
        // Arrange
        var file = Grid((_, _) => -50);

        // Act
        var shape = TerrainShape.Of(file);

        // Assert
        Assert.Equal(new TerrainShape(null, 0), shape);
    }

    /// <summary>Land westlich des Platzes, ab dem Platz fällt der Grund nach Osten 2 m pro Meter (63°) bis 100 m Tiefe.</summary>
    internal static byte[] Slope(int distanceTo30)
    {
        var shore = TerrainRules.HalfSize + distanceTo30 - 15;
        return Grid((x, _) => x <= shore ? (short)10 : (short)Math.Max(-1000, -(x - shore) * 20));
    }

    private static byte[] Grid(Func<int, int, short> height)
    {
        const int points = TerrainRules.Points;
        var values = new short[points * points];
        for (var y = 0; y < points; y++)
        {
            for (var x = 0; x < points; x++)
            {
                values[y * points + x] = height(x, y);
            }
        }

        var bytes = new byte[values.Length * 2];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }
}
