using Tauchplaetze.Core.Features.Terrain;

namespace Tauchplaetze.Core.Tests.Features.Terrain;

public class TerrainGridTests
{
    private const double Surface = 400;

    [Fact]
    public void Seegrund_geht_vor_Land_und_die_Hoehe_zaehlt_in_Dezimetern_ab_dem_Seespiegel()
    {
        // Arrange
        var grid = TerrainGrid.Around(47.30, 8.58);
        Cover(grid, (e, n) => grid.AddLand(e, n, Surface + 12));
        Cover(grid, (e, n) =>
        {
            if (n < grid.North + TerrainRules.HalfSize)
            {
                grid.AddLake(e, n, Surface - 25, 1);
            }
        });

        // Act
        var heights = Decode(grid.Encode(Surface)!);

        // Assert
        Assert.Equal(-250, heights[0]);
        Assert.Equal(120, heights[^1]);
    }

    [Fact]
    public void Ein_zu_flacher_Ausschnitt_oder_eine_grosse_Luecke_gibt_kein_Raster()
    {
        // Arrange
        var shallow = TerrainGrid.Around(47.30, 8.58);
        Cover(shallow, (e, n) => shallow.AddLake(e, n, Surface - 4, 1));
        var gap = TerrainGrid.Around(47.30, 8.58);
        Cover(gap, (e, n) =>
        {
            if (e > gap.East + 20)
            {
                gap.AddLake(e, n, Surface - 30, 1);
            }
        });

        // Act
        var fromShallow = shallow.Encode(Surface);
        var fromGap = gap.Encode(Surface);

        // Assert
        Assert.Null(fromShallow);
        Assert.Null(fromGap);
    }

    private static void Cover(TerrainGrid grid, Action<int, int> add)
    {
        for (var e = 0; e < TerrainRules.Points; e++)
        {
            for (var n = 0; n < TerrainRules.Points; n++)
            {
                add(grid.East + e * TerrainRules.Cell, grid.North + n * TerrainRules.Cell);
            }
        }
    }

    private static short[] Decode(byte[] data)
    {
        var values = new short[data.Length / 2];
        Buffer.BlockCopy(data, 0, values, 0, data.Length);
        return values;
    }
}
