namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>
/// Form des Seegrunds um einen Platz, gelesen aus seinem Höhenraster (Story 015).
/// <see cref="DistanceTo30"/> ist der Abstand in Metern vom Platz bis zur ersten Stelle mit 30 m Tiefe, <c>null</c> ohne solche Stelle.
/// <see cref="SteepShare"/> ist der Anteil des Seegrunds zwischen 3 und 60 m Tiefe im Umkreis von 150 m, der mindestens 45° steil ist.
/// </summary>
public record TerrainShape(int? DistanceTo30, double SteepShare)
{
    private const int Radius = 150;
    private const int Step = 2;
    private const int SlopeBase = 2;
    private const short ShallowDecimetres = -30;
    private const short DeepDecimetres = -600;
    private const short Depth30Decimetres = -300;
    private const double SteepDegrees = 45;

    /// <summary>Liest ein Raster im Format von <see cref="TerrainGrid.Encode"/>. Die Kantenlänge folgt aus der Grösse (400 m, alte Raster mit 2 m Abstand).</summary>
    public static TerrainShape? Of(byte[] file)
    {
        var points = (int)Math.Sqrt(file.Length / 2);
        if (points < 3 || points * points * 2 != file.Length)
        {
            return null;
        }

        var values = new short[points * points];
        Buffer.BlockCopy(file, 0, values, 0, file.Length);
        var grid = new Grid(values, points);
        return new TerrainShape(grid.DistanceTo(Depth30Decimetres), grid.SteepShare());
    }

    private sealed class Grid(short[] values, int points)
    {
        private readonly double metresPerCell = TerrainRules.HalfSize * 2.0 / (points - 1);
        private readonly int center = (points - 1) / 2;

        public int? DistanceTo(short depth)
        {
            double? best = null;
            foreach (var (x, y, distance) in Cells(TerrainRules.HalfSize, 1))
            {
                if (At(x, y) <= depth && (best is null || distance < best))
                {
                    best = distance;
                }
            }

            return best is { } metres ? (int)Math.Round(metres) : null;
        }

        public double SteepShare()
        {
            var (steep, all) = (0, 0);
            var minSlope = Math.Tan(SteepDegrees * Math.PI / 180);
            var offset = Math.Max(1, (int)Math.Round(SlopeBase / metresPerCell));
            foreach (var (x, y, _) in Cells(Radius, Step))
            {
                var z = At(x, y);
                if (z > ShallowDecimetres || z < DeepDecimetres || x < offset || y < offset || x >= points - offset || y >= points - offset)
                {
                    continue;
                }

                var run = 2 * offset * metresPerCell * 10;
                var gx = (At(x + offset, y) - At(x - offset, y)) / run;
                var gy = (At(x, y + offset) - At(x, y - offset)) / run;
                all++;
                steep += Math.Sqrt(gx * gx + gy * gy) >= minSlope ? 1 : 0;
            }

            return all == 0 ? 0 : Math.Round((double)steep / all, 3);
        }

        private short At(int x, int y) => values[y * points + x];

        private IEnumerable<(int X, int Y, double Distance)> Cells(int radiusMetres, int stepMetres)
        {
            var step = Math.Max(1, (int)Math.Round(stepMetres / metresPerCell));
            var reach = (int)(radiusMetres / metresPerCell);
            for (var y = Math.Max(0, center - reach); y <= Math.Min(points - 1, center + reach); y += step)
            {
                for (var x = Math.Max(0, center - reach); x <= Math.Min(points - 1, center + reach); x += step)
                {
                    var distance = Math.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) * metresPerCell;
                    if (distance <= radiusMetres)
                    {
                        yield return (x, y, distance);
                    }
                }
            }
        }
    }
}
