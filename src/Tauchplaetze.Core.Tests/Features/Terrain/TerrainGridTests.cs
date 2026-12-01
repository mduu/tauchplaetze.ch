using System.Globalization;
using System.Text;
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
    public void Zeigt_swissALTI3D_zwischen_Ufer_und_Seegrund_nur_den_Wasserspiegel_faellt_der_Grund_gleichmaessig_ab()
    {
        // Arrange
        var grid = TerrainGrid.Around(47.30, 8.58);
        const int shore = 100;
        const int lake = 110;
        Cover(grid, (e, n) =>
        {
            var x = e - grid.East;
            if (x < lake)
            {
                grid.AddLand(e, n, x < shore ? Surface + 2 : Surface);
            }
            else
            {
                grid.AddLake(e, n, Surface - 6, 1);
            }
        });

        // Act
        var heights = Decode(grid.Encode(Surface)!);
        var row = Enumerable.Range(shore / TerrainRules.Cell, (lake - shore) / TerrainRules.Cell + 1)
            .Select(col => heights[TerrainRules.Points * (TerrainRules.Points / 2) + col])
            .ToList();

        // Assert
        Assert.InRange(row[row.Count / 2], -45, -15);
        Assert.Equal(row.OrderByDescending(h => h), row);
    }

    [Fact]
    public void Land_ueber_der_Schwelle_und_eine_Senke_ohne_Verbindung_zum_See_bleiben_Land()
    {
        // Arrange
        var grid = TerrainGrid.Around(47.30, 8.58);
        Cover(grid, (e, n) =>
        {
            var x = e - grid.East;
            switch (x)
            {
                case >= 20 and < 30:
                    grid.AddLand(e, n, Surface - 5);
                    break;
                case < 100:
                    grid.AddLand(e, n, Surface + 2);
                    break;
                case < 110:
                    grid.AddLand(e, n, Surface + 0.4);
                    break;
                default:
                    grid.AddLake(e, n, Surface - 6, 1);
                    break;
            }
        });

        // Act
        var heights = Decode(grid.Encode(Surface)!);
        var middle = TerrainRules.Points * (TerrainRules.Points / 2);

        // Assert
        Assert.True(heights[middle + 104 / TerrainRules.Cell] > 0);
        Assert.Equal(-50, heights[middle + 25 / TerrainRules.Cell]);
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

    [Fact]
    public async Task Eine_Kachel_von_swissBATHY3D_beginnt_im_Norden_und_laesst_Fuellwerte_weg()
    {
        // Arrange
        var grid = TerrainGrid.Around(47.30, 8.58);
        const int size = 4;
        const int count = (TerrainRules.HalfSize * 2 + 20) / size;
        var left = grid.East - 10;
        var bottom = grid.North - 10;
        var ascii = new StringBuilder($"ncols {count}\nnrows {count}\nxllcorner {left}\nyllcorner {bottom}\ncellsize {size}\nNODATA_value -9999\n");
        for (var row = 0; row < count; row++)
        {
            var north = bottom + (count - row - 0.5) * size;
            var height = north > grid.North + TerrainRules.HalfSize ? Surface - 10 : Surface - 30;
            var values = Enumerable.Range(0, count).Select(col => col == 10 ? "-9999" : height.ToString(CultureInfo.InvariantCulture));
            ascii.Append(string.Join(' ', values)).Append('\n');
        }

        // Act
        await grid.ReadLakeAscii(new MemoryStream(Encoding.ASCII.GetBytes(ascii.ToString())), CancellationToken.None);
        var heights = Decode(grid.Encode(Surface)!);

        // Assert
        Assert.Equal(-300, heights[TerrainRules.Points * 10 + 100]);
        Assert.Equal(-100, heights[^(TerrainRules.Points * 10 + 100)]);
        Assert.Equal(-300, heights.Min());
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
