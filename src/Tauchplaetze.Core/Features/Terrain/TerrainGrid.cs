using System.Globalization;
using System.Text;
using Tauchplaetze.Core.CrossCutting.Geo;

namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>
/// Der Ausschnitt eines Platzes: <see cref="TerrainRules.Points"/> × <see cref="TerrainRules.Points"/> Punkte im Abstand von <see cref="TerrainRules.Cell"/> m
/// ab der Ecke <see cref="East"/>, <see cref="North"/> (LV95, Südwesten). Seegrund aus swissBATHY3D, Land aus swissALTI3D.
/// </summary>
internal sealed class TerrainGrid
{
    private const int Points = TerrainRules.Points;
    private const int Cell = TerrainRules.Cell;
    private const int Size = TerrainRules.HalfSize * 2;
    private const int LandCell = 2;
    private const int MaxFillPasses = 6 / Cell;
    private const int SmoothPasses = 3 * (2 / Cell) * (2 / Cell);
    private const int ShoreBandBelowDecimetres = -40;
    private const int ShoreBandAboveDecimetres = 30;

    /// <summary>Bis so hoch über dem Seespiegel kann ein Wert von swissALTI3D der Wasserspiegel sein (der Spiegel schwankt).</summary>
    private const int WaterSurfaceDecimetres = 3;

    /// <summary>Werte darunter sind Füllwerte, kein Seegrund (der tiefste Seegrund der Schweiz liegt rund 180 m unter Meer).</summary>
    private const double ImpossibleHeight = -1000;

    private readonly float[] lakeSum = new float[Points * Points];
    private readonly short[] lakeCount = new short[Points * Points];
    private readonly float[] landSum = new float[Points * Points];
    private readonly short[] landCount = new short[Points * Points];

    private TerrainGrid(int east, int north)
    {
        East = east;
        North = north;
    }

    public int East { get; }

    public int North { get; }

    public bool HasLake => lakeCount.Any(c => c > 0);

    /// <summary>Der Ausschnitt um eine Koordinate, ausgerichtet auf das Raster von <see cref="Cell"/> m.</summary>
    public static TerrainGrid Around(double latitude, double longitude)
    {
        var (east, north) = Lv95.FromWgs84(latitude, longitude);
        return new TerrainGrid(
            (int)Math.Round(east / Cell) * Cell - TerrainRules.HalfSize,
            (int)Math.Round(north / Cell) * Cell - TerrainRules.HalfSize);
    }

    /// <summary>Die Kacheln von 1 km (LV95 in km), die der Ausschnitt berührt.</summary>
    public IReadOnlyList<(int E, int N)> Tiles()
    {
        var tiles = new List<(int, int)>();
        for (var e = (East - Cell) / 1000; e <= (East + Points * Cell) / 1000; e++)
        {
            for (var n = (North - Cell) / 1000; n <= (North + Points * Cell) / 1000; n++)
            {
                tiles.Add((e, n));
            }
        }

        return tiles;
    }

    /// <summary>Ein Wert von swissBATHY3D gilt für alle Punkte in seiner Zelle (1 m, am Bodensee 3 m), mindestens für die Punkte bis 1 m.</summary>
    public void AddLake(double east, double north, double height, double cellSize)
    {
        foreach (var i in Near(east, north, Math.Max(Cell, cellSize) / 2))
        {
            lakeSum[i] += (float)height;
            lakeCount[i]++;
        }
    }

    /// <summary>swissALTI3D liegt um 1 m versetzt zu den Punkten des Rasters. Ein Wert zählt darum für alle Punkte, die höchstens 1 m entfernt liegen.</summary>
    public void AddLand(double east, double north, double height)
    {
        foreach (var i in Near(east, north, Math.Max(Cell, LandCell) / 2.0))
        {
            landSum[i] += (float)height;
            landCount[i]++;
        }
    }

    /// <summary>
    /// Das Raster als <c>Int16</c> little-endian in Dezimetern über (+) oder unter (−) <paramref name="surface"/>, Zeile für Zeile von Süden nach Norden.
    /// Seegrund geht vor Land. Wo swissALTI3D zwischen Ufer und Seegrund nur den Wasserspiegel zeigt, fällt der Grund gleichmässig vom Ufer zum Seegrund ab.
    /// Schmale Lücken füllt der Mittelwert der Nachbarn. <c>null</c>, wenn Lücken bleiben oder der Ausschnitt zu flach ist.
    /// </summary>
    public byte[]? Encode(double surface)
    {
        var values = new short[Points * Points];
        for (var i = 0; i < values.Length; i++)
        {
            double? height = lakeCount[i] > 0 ? lakeSum[i] / lakeCount[i] : landCount[i] > 0 ? landSum[i] / landCount[i] : null;
            values[i] = height is { } h ? (short)Math.Clamp(Math.Round((h - surface) * 10), short.MinValue + 1, short.MaxValue) : short.MinValue;
        }

        RampToShore(values);
        Fill(values);
        if (values.Contains(short.MinValue) || values.Min() > -TerrainRules.MinDepthDecimetres)
        {
            return null;
        }

        SmoothShore(values);
        var bytes = new byte[values.Length * 2];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    /// <summary>Liest eine Kachel von swissBATHY3D (ESRI ASCII Grid) und übernimmt nur die Zeilen im Ausschnitt.</summary>
    public async Task ReadLakeAscii(Stream stream, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1 << 20);
        var header = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < 6; i++)
        {
            var parts = (await reader.ReadLineAsync(ct))!.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            header[parts[0]] = double.Parse(parts[1], CultureInfo.InvariantCulture);
        }

        var rows = (int)header["nrows"];
        var size = header["cellsize"];
        var left = header["xllcorner"];
        var top = header["yllcorner"] + rows * size;
        var noData = header["nodata_value"];
        for (var row = 0; row < rows; row++)
        {
            var line = await reader.ReadLineAsync(ct);
            var north = top - (row + 0.5) * size;
            if (line is null || north < North - Cell || north > North + Size + Cell)
            {
                continue;
            }

            var span = line.AsSpan();
            var col = 0;
            foreach (var range in span.Split(' '))
            {
                var token = span[range];
                if (token.IsEmpty)
                {
                    continue;
                }

                var east = left + (col + 0.5) * size;
                col++;
                if (east < East - Cell || east > East + Size + Cell)
                {
                    continue;
                }

                var value = double.Parse(token, CultureInfo.InvariantCulture);
                if (value != noData && value >= ImpossibleHeight)
                {
                    AddLake(east, north, value, size);
                }
            }
        }
    }

    /// <summary>Liest eine Kachel von swissALTI3D (XYZ, 2 m).</summary>
    public void ReadLandXyz(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1 << 20);
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 || !double.TryParse(parts[0], CultureInfo.InvariantCulture, out var east)
                || !double.TryParse(parts[1], CultureInfo.InvariantCulture, out var north)
                || !double.TryParse(parts[2], CultureInfo.InvariantCulture, out var height))
            {
                continue;
            }

            if (height >= ImpossibleHeight)
            {
                AddLand(east, north, height);
            }
        }
    }

    private IEnumerable<int> Near(double east, double north, double reach)
    {
        var x = (east - East) / Cell;
        var y = (north - North) / Cell;
        var r = reach / Cell;
        for (var row = (int)Math.Ceiling(y - r); row <= (int)Math.Floor(y + r); row++)
        {
            for (var col = (int)Math.Ceiling(x - r); col <= (int)Math.Floor(x + r); col++)
            {
                if (col is >= 0 and < Points && row is >= 0 and < Points)
                {
                    yield return row * Points + col;
                }
            }
        }
    }

    /// <summary>
    /// Glättet den Übergang zwischen Seegrund und Land: swissBATHY3D endet rund einen Meter unter dem Wasserspiegel, swissALTI3D zeigt dort den Spiegel.
    /// Ohne Glättung entsteht am Ufer eine gezackte Stufe.
    /// </summary>
    private static void SmoothShore(short[] values)
    {
        for (var pass = 0; pass < SmoothPasses; pass++)
        {
            var next = (short[])values.Clone();
            for (var row = 1; row < Points - 1; row++)
            {
                for (var col = 1; col < Points - 1; col++)
                {
                    var i = row * Points + col;
                    if (values[i] is < ShoreBandBelowDecimetres or > ShoreBandAboveDecimetres)
                    {
                        continue;
                    }

                    next[i] = (short)((values[i] * 4 + values[i - 1] + values[i + 1] + values[i - Points] + values[i + Points]) / 8);
                }
            }

            Array.Copy(next, values, values.Length);
        }
    }

    /// <summary>
    /// swissBATHY3D endet oft einige Meter vor dem Ufer, an Mauern auch in mehreren Metern Tiefe. Dazwischen misst swissALTI3D den Wasserspiegel, nicht den Grund.
    /// Diese Punkte (Land auf Höhe des Spiegels, mit dem Seegrund verbunden) bekommen eine Rampe: 0 an der Uferlinie, der nächste Wert von swissBATHY3D am Seegrund.
    /// </summary>
    private void RampToShore(short[] values)
    {
        var water = WaterSurface(values);
        var (lakeDistance, lakeValue) = Distances(values, water, i => lakeCount[i] > 0);
        var (landDistance, _) = Distances(values, water, i => lakeCount[i] == 0 && landCount[i] > 0 && !water[i]);
        for (var i = 0; i < values.Length; i++)
        {
            if (!water[i] || lakeDistance[i] == int.MaxValue)
            {
                continue;
            }

            values[i] = landDistance[i] == int.MaxValue
                ? lakeValue[i]
                : (short)Math.Round((double)lakeValue[i] * landDistance[i] / (landDistance[i] + lakeDistance[i]));
        }
    }

    /// <summary>Punkte aus swissALTI3D höchstens <see cref="WaterSurfaceDecimetres"/> über dem Spiegel, die über solche Punkte am Seegrund hängen.</summary>
    private bool[] WaterSurface(short[] values)
    {
        var water = new bool[values.Length];
        var queue = new Queue<int>();
        for (var i = 0; i < values.Length; i++)
        {
            if (lakeCount[i] > 0)
            {
                queue.Enqueue(i);
            }
        }

        while (queue.TryDequeue(out var i))
        {
            foreach (var next in Neighbours(i))
            {
                if (!water[next] && lakeCount[next] == 0 && landCount[next] > 0 && values[next] <= WaterSurfaceDecimetres)
                {
                    water[next] = true;
                    queue.Enqueue(next);
                }
            }
        }

        return water;
    }

    /// <summary>Schritte durch die Wasserpunkte bis zum nächsten Punkt, der <paramref name="isSource"/> erfüllt, und dessen Wert.</summary>
    private static (int[] Distance, short[] Value) Distances(short[] values, bool[] water, Func<int, bool> isSource)
    {
        var distance = new int[values.Length];
        var value = new short[values.Length];
        Array.Fill(distance, int.MaxValue);
        var queue = new Queue<int>();
        for (var i = 0; i < values.Length; i++)
        {
            if (isSource(i))
            {
                (distance[i], value[i]) = (0, values[i]);
                queue.Enqueue(i);
            }
        }

        while (queue.TryDequeue(out var i))
        {
            foreach (var next in Neighbours(i))
            {
                if (water[next] && distance[next] == int.MaxValue)
                {
                    (distance[next], value[next]) = (distance[i] + 1, value[i]);
                    queue.Enqueue(next);
                }
            }
        }

        return (distance, value);
    }

    private static IEnumerable<int> Neighbours(int i)
    {
        var (row, col) = Math.DivRem(i, Points);
        if (row > 0)
        {
            yield return i - Points;
        }

        if (row < Points - 1)
        {
            yield return i + Points;
        }

        if (col > 0)
        {
            yield return i - 1;
        }

        if (col < Points - 1)
        {
            yield return i + 1;
        }
    }

    private static void Fill(short[] values)
    {
        for (var pass = 0; pass < MaxFillPasses && values.Contains(short.MinValue); pass++)
        {
            var next = (short[])values.Clone();
            for (var row = 0; row < Points; row++)
            {
                for (var col = 0; col < Points; col++)
                {
                    if (values[row * Points + col] != short.MinValue)
                    {
                        continue;
                    }

                    var sum = 0;
                    var count = 0;
                    foreach (var (r, c) in new[] { (row - 1, col), (row + 1, col), (row, col - 1), (row, col + 1) })
                    {
                        if (r is >= 0 and < Points && c is >= 0 and < Points && values[r * Points + c] != short.MinValue)
                        {
                            sum += values[r * Points + c];
                            count++;
                        }
                    }

                    if (count > 0)
                    {
                        next[row * Points + col] = (short)(sum / count);
                    }
                }
            }

            Array.Copy(next, values, values.Length);
        }
    }
}
