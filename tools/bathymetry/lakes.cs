#:property PublishAot=false

// Rechnet aus swissBATHY3D (swisstopo, OGD, «© swisstopo») pro See ein grobes Modell für die 3D-Ansicht auf der Gewässerseite.
// Aufruf aus dem Repository: dotnet run tools/bathymetry/lakes.cs [-- --water walensee]
// Ergebnis: src/Tauchplaetze.Web/wwwroot/lakes3d/{gewässer}.bin und die Masse in src/Tauchplaetze.Core/Features/WaterBodies/Seed/lake-models.json.
// Braucht die Downloads von contours.cs in tools/bathymetry/out/. Ablauf und Regeln: specs/data-sources.md, «Modell eines ganzen Sees».

using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

const int MaxPoints = 1000;
const int DiveDepth = 40;
const string Identify = "https://api3.geo.admin.ch/rest/services/api/MapServer/identify";
const string UserAgent = "tauchplaetze.ch bathymetry (https://tauchplaetze.ch)";
int[] cells = [5, 10, 15, 20, 25, 30, 40, 50, 75, 100];

// Unser Slug, der See in swissBATHY3D und bei geteilten Seen ein Punkt (LV95) im gewünschten Teil.
(string Water, string Lake, (double E, double N)? Part)[] waters =
[
    ("aegerisee", "aegerisee", null),
    ("baldeggersee", "baldeggersee", null),
    ("bielersee", "bielersee", null),
    ("bodensee-obersee", "bodensee", (2_745_000, 1_274_000)),
    ("bodensee-untersee", "bodensee", (2_720_000, 1_281_500)),
    ("brienzersee", "brienzersee", null),
    ("genfersee", "lacleman", null),
    ("hallwilersee", "hallwilersee", null),
    ("lago-maggiore", "lagomaggiore", null),
    ("lungerersee", "lungernsee", null),
    ("neuenburgersee", "lacneuchatel", null),
    ("sarnersee", "sarnersee", null),
    ("silsersee", "silsersee", null),
    ("silvaplanersee", "silvaplanersee", null),
    ("thunersee", "thunersee", null),
    ("vierwaldstaettersee", "vierwaldstaettersee", null),
    ("walensee", "walensee", null),
    ("zuerichsee", "zuerichsee", null),
    ("zugersee", "zugersee", null),
];

var root = FindRepositoryRoot();
var cacheDir = Path.Combine(root, "tools", "bathymetry", "out");
var outDir = Path.Combine(root, "src", "Tauchplaetze.Web", "wwwroot", "lakes3d");
var modelsPath = Path.Combine(root, "src", "Tauchplaetze.Core", "Features", "WaterBodies", "Seed", "lake-models.json");
var surfaces = JsonNode.Parse(File.ReadAllText(Path.Combine(root, "src", "Tauchplaetze.Web", "wwwroot", "bathymetry", "index.json")))!["lakes"]!;
var position = Array.IndexOf(args, "--water");
var only = position >= 0 ? args[position + 1] : null;
Directory.CreateDirectory(outDir);

foreach (var group in waters.Where(w => only is null || w.Water == only).GroupBy(w => w.Lake))
{
    var surface = (double)surfaces[group.Key]!["surface"]!;
    var blocks = Blocks.Read(Path.Combine(cacheDir, $"{group.Key}.zip"), surface);
    foreach (var (water, _, part) in group)
    {
        var lake = part is { } p ? blocks.Part(p.E, p.N) : blocks;
        var filled = lake.FillShore(await Shoreline(water, lake.Deepest()));
        Console.Write($"{filled:0.0} % des Sees ohne Messung am Ufer ergänzt. ");
        Write(water, lake);
    }
}

void Write(string water, Blocks blocks)
{
    var (left, bottom, right, top) = blocks.Bounds();
    var cell = cells.First(c => Math.Max(right - left, top - bottom) * Blocks.Size / c + 3 <= MaxPoints);
    var (points, rows) = ((int)Math.Ceiling((right - left + 1.0) * Blocks.Size / cell) + 2, (int)Math.Ceiling((top - bottom + 1.0) * Blocks.Size / cell) + 2);
    var perCell = cell / Blocks.Size;
    var radius = Math.Max(6, Math.Max(right - left, top - bottom) / 400);
    var heights = new short[points * rows];
    var steepness = new byte[points * rows];
    Array.Fill(heights, short.MinValue);
    Array.Fill(steepness, byte.MaxValue);

    Parallel.For(0, rows, row =>
    {
        for (var column = 0; column < points; column++)
        {
            var (x, y) = (left + (column - 1) * perCell, bottom + (row - 1) * perCell);
            if (blocks.IsLake(x + perCell / 2, y + perCell / 2) && blocks.MeanHeight(x, y, perCell) is { } height)
            {
                heights[row * points + column] = (short)Math.Round(Math.Min(0, height) * 10);
            }

            if (blocks.Steepness(x + perCell / 2, y + perCell / 2, radius, DiveDepth) is { } degrees)
            {
                steepness[row * points + column] = (byte)Math.Round(degrees);
            }
        }
    });

    var shore = Shore(heights, points, rows).Where(i => !blocks.IsLake(left + (i % points - 1) * perCell + perCell / 2, bottom + (i / points - 1) * perCell + perCell / 2)).ToList();
    foreach (var i in shore)
    {
        heights[i] = 0;
    }

    var bytes = new byte[heights.Length * 3];
    for (var i = 0; i < heights.Length; i++)
    {
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), heights[i]);
    }

    steepness.CopyTo(bytes, heights.Length * 2);
    File.WriteAllBytes(Path.Combine(outDir, $"{water}.bin"), bytes);

    var models = File.Exists(modelsPath) ? JsonNode.Parse(File.ReadAllText(modelsPath))!.AsObject() : [];
    var model = models[water]?.AsObject() ?? [];
    model["east"] = (left - 1.0 * perCell + perCell / 2.0) * Blocks.Size;
    model["north"] = (bottom - 1.0 * perCell + perCell / 2.0) * Blocks.Size;
    model["cell"] = cell;
    model["columns"] = points;
    model["rows"] = rows;
    model["rivers"] ??= new JsonArray();
    models[water] = model;
    var sorted = new JsonObject(models.OrderBy(m => m.Key, StringComparer.Ordinal).Select(m => KeyValuePair.Create(m.Key, m.Value?.DeepClone())));
    File.WriteAllText(modelsPath, sorted.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");

    var classes = steepness.Where((s, i) => s != byte.MaxValue && heights[i] != short.MinValue).GroupBy(s => s < 10 ? "flach" : s < 25 ? "geneigt" : s < 45 ? "steil" : "Wand").ToDictionary(g => g.Key, g => g.Count());
    using var packed = new MemoryStream();
    using (var brotli = new BrotliStream(packed, CompressionLevel.SmallestSize, true))
    {
        brotli.Write(bytes);
    }

    Console.WriteLine($"{water}: {points} × {rows} Punkte zu {cell} m, tiefster {heights.Where(h => h != short.MinValue).Min() / 10.0} m, {packed.Length / 1024} KB Brotli, {string.Join(", ", classes.OrderBy(c => c.Key).Select(c => $"{c.Key} {c.Value}"))}");
}

// Uferlinie mit Inseln aus «Seen» (BAFU, VECTOR25) in LV95, gesucht am tiefsten Punkt. Cache: tools/bathymetry/out/shores/.
async Task<List<List<(double E, double N)>>> Shoreline(string water, (double E, double N) point)
{
    var path = Path.Combine(cacheDir, "shores", $"{water}.json");
    if (!File.Exists(path))
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var at = FormattableString.Invariant($"{point.E:0},{point.N:0}");
        var start = new System.Diagnostics.ProcessStartInfo("curl", ["-A", UserAgent, "-s", "--fail", "--max-time", "120", "-o", path,
            $"{Identify}?geometry={at}&geometryType=esriGeometryPoint&sr=2056&tolerance=0&layers=all:ch.bafu.vec25-seen&returnGeometry=true&geometryFormat=geojson"]);
        using var process = System.Diagnostics.Process.Start(start)!;
        await process.WaitForExitAsync();
    }

    var lake = JsonNode.Parse(await File.ReadAllTextAsync(path))!["results"]!.AsArray().Single()!;
    return [.. lake["geometry"]!["coordinates"]!.AsArray().SelectMany(polygon => polygon!.AsArray())
        .Select(ring => ring!.AsArray().Select(p => ((double)p![0]!, (double)p[1]!)).ToList())];
}

// Der Rand des Sees: Punkte ohne Daten neben einem Punkt mit Daten, auf dem Seespiegel.
static List<int> Shore(short[] heights, int columns, int rows) =>
    [.. Enumerable.Range(0, heights.Length).Where(i => heights[i] == short.MinValue && Neighbours(i, columns, rows).Any(n => heights[n] != short.MinValue))];

static IEnumerable<int> Neighbours(int index, int columns, int rows)
{
    var (row, column) = Math.DivRem(index, columns);
    for (var r = Math.Max(0, row - 1); r <= Math.Min(rows - 1, row + 1); r++)
    {
        for (var c = Math.Max(0, column - 1); c <= Math.Min(columns - 1, column + 1); c++)
        {
            yield return r * columns + c;
        }
    }
}

static string FindRepositoryRoot()
{
    var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
    {
        directory = directory.Parent;
    }

    return directory?.FullName ?? throw new InvalidOperationException("Aufruf aus dem Repository tauchplaetze.ch nötig.");
}

/// <summary>Der Seegrund in Metern unter dem Seespiegel (negativ), gemittelt auf Blöcke von 5 m × 5 m. <c>NaN</c> ohne Daten.</summary>
sealed class Blocks(int left, int bottom, int width, int height, float[] values)
{
    public const int Size = 5;

    public static Blocks Read(string zipPath, double surface)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        var tiles = zip.Entries.Where(e => e.Name.EndsWith(".asc", StringComparison.OrdinalIgnoreCase)).Select(e => ReadTile(e, surface)).ToList();
        var (left, bottom) = (tiles.Min(t => t.X), tiles.Min(t => t.Y));
        var (width, height) = (tiles.Max(t => t.X + t.Width) - left, tiles.Max(t => t.Y + t.Height) - bottom);
        var sums = new float[(long)width * height];
        var counts = new byte[sums.Length];
        foreach (var tile in tiles)
        {
            for (var i = 0; i < tile.Sums.Length; i++)
            {
                var target = (tile.Y - bottom + i / tile.Width) * width + tile.X - left + i % tile.Width;
                sums[target] += tile.Sums[i];
                counts[target] += tile.Counts[i];
            }
        }

        for (var i = 0; i < sums.Length; i++)
        {
            sums[i] = counts[i] == 0 ? float.NaN : sums[i] / counts[i];
        }

        return new Blocks(left, bottom, width, height, sums);
    }

    private static (int X, int Y, int Width, int Height, float[] Sums, byte[] Counts) ReadTile(ZipArchiveEntry entry, double surface)
    {
        using var reader = new StreamReader(entry.Open(), Encoding.ASCII, false, 1 << 20);
        var header = Enumerable.Range(0, 6).Select(_ => reader.ReadLine()!.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(p => p[0], p => double.Parse(p[1], CultureInfo.InvariantCulture), StringComparer.OrdinalIgnoreCase);
        var (columns, rows, size, noData) = ((int)header["ncols"], (int)header["nrows"], header["cellsize"], header["nodata_value"]);
        var top = header["yllcorner"] + rows * size;
        var (x, y) = ((int)Math.Floor(header["xllcorner"] / Size), (int)Math.Floor(header["yllcorner"] / Size));
        var (width, height) = ((int)Math.Ceiling(columns * size / Size) + 1, (int)Math.Ceiling(rows * size / Size) + 1);
        var (sums, counts) = (new float[width * height], new byte[width * height]);
        for (var row = 0; row < rows; row++)
        {
            var by = (int)Math.Floor((top - (row + 0.5) * size) / Size) - y;
            var line = reader.ReadLine()!.AsSpan();
            var column = 0;
            foreach (var range in line.Split(' '))
            {
                if (line[range].IsEmpty || column == columns)
                {
                    continue;
                }

                var value = double.Parse(line[range], CultureInfo.InvariantCulture);
                if (value != noData)
                {
                    var bx = (int)Math.Floor((header["xllcorner"] + (column + 0.5) * size) / Size) - x;
                    sums[by * width + bx] += (float)(value - surface);
                    counts[by * width + bx]++;
                }

                column++;
            }
        }

        return (x, y, width, height, sums, counts);
    }

    /// <summary>Der zusammenhängende Teil um einen Punkt. Der Seerhein bei Konstanz trennt Ober- und Untersee.</summary>
    public Blocks Part(double east, double north)
    {
        const int CutEast = 2_730_600;
        var part = new float[values.Length];
        Array.Fill(part, float.NaN);
        var stack = new Stack<int>([((int)(north / Size) - bottom) * width + (int)(east / Size) - left]);
        while (stack.TryPop(out var i))
        {
            var (y, x) = Math.DivRem(i, width);
            var cut = (x + left) == CutEast / Size && (y + bottom) * Size is > 1_279_000 and < 1_282_000;
            if (float.IsNaN(values[i]) || !float.IsNaN(part[i]) || cut)
            {
                continue;
            }

            part[i] = values[i];
            if (x > 0) { stack.Push(i - 1); }
            if (x < width - 1) { stack.Push(i + 1); }
            if (y > 0) { stack.Push(i - width); }
            if (y < height - 1) { stack.Push(i + width); }
        }

        return new Blocks(left, bottom, width, height, part);
    }

    private bool[] lake = [];

    public bool IsLake(int x, int y) => x >= left && y >= bottom && x < left + width && y < bottom + height && lake[(y - bottom) * width + x - left];

    /// <summary>Der tiefste Punkt in LV95.</summary>
    public (double E, double N) Deepest()
    {
        var best = 0;
        for (var i = 0; i < values.Length; i++)
        {
            best = float.IsNaN(values[best]) || values[i] < values[best] ? i : best;
        }

        return ((left + best % width + 0.5) * Size, (bottom + best / width + 0.5) * Size);
    }

    /// <summary>
    /// swissBATHY3D endet vor dem Ufer, oft erst in einigen Metern Tiefe. Der Streifen bis zur Uferlinie fällt gleichmässig vom Seespiegel
    /// bis zur nächsten Messung ab. Weiter als 400 m von Ufer oder Messung bleibt er leer. Ergebnis: Anteil am See in Prozent.
    /// </summary>
    public double FillShore(List<List<(double E, double N)>> rings)
    {
        lake = Rasterize(rings);
        var fromData = Spread(i => !float.IsNaN(values[i]));
        var fromShore = Spread(i => !lake[i]);
        var filled = 0;
        foreach (var (i, (steps, source)) in fromData)
        {
            if (fromShore.TryGetValue(i, out var shore))
            {
                values[i] = values[source] * shore.Steps / (shore.Steps + steps);
                filled++;
            }
        }

        return 100.0 * filled / lake.Count(l => l);
    }

    /// <summary>Abstand und Herkunft der leeren Blöcke im See, von allen Blöcken mit <paramref name="isSource"/> aus.</summary>
    private Dictionary<int, (int Steps, int Source)> Spread(Func<int, bool> isSource)
    {
        const int MaxSteps = 400 / Size;
        var reached = new Dictionary<int, (int Steps, int Source)>();
        var queue = new Queue<int>();
        bool Empty(int i) => lake[i] && float.IsNaN(values[i]);
        IEnumerable<int> Around(int i) => ((int[])[i - 1, i + 1, i - width, i + width]).Where(n => n >= 0 && n < values.Length);
        for (var i = 0; i < values.Length; i++)
        {
            if (Empty(i) && Around(i).Where(isSource).ToList() is [var source, ..])
            {
                reached[i] = (1, source);
                queue.Enqueue(i);
            }
        }

        while (queue.TryDequeue(out var i))
        {
            var (steps, source) = reached[i];
            foreach (var next in Around(i).Where(n => steps < MaxSteps && Empty(n) && !reached.ContainsKey(n)))
            {
                reached[next] = (steps + 1, source);
                queue.Enqueue(next);
            }
        }

        return reached;
    }

    private bool[] Rasterize(List<List<(double E, double N)>> rings)
    {
        var inside = new bool[values.Length];
        Parallel.For(0, height, row =>
        {
            var north = (bottom + row + 0.5) * Size;
            var crossings = rings.SelectMany(ring => ring.Zip(ring.Skip(1)))
                .Where(s => s.First.N <= north != s.Second.N <= north)
                .Select(s => s.First.E + (north - s.First.N) / (s.Second.N - s.First.N) * (s.Second.E - s.First.E))
                .Order().ToList();
            foreach (var pair in crossings.Chunk(2))
            {
                for (var x = Math.Max(left, (int)Math.Ceiling(pair[0] / Size - 0.5)); x < Math.Min(left + width, pair[1] / Size - 0.5); x++)
                {
                    inside[row * width + x - left] = true;
                }
            }
        });
        return inside;
    }

    /// <summary>Der kleinste Ausschnitt mit Daten, in Blöcken.</summary>
    public (int Left, int Bottom, int Right, int Top) Bounds()
    {
        var (minX, minY, maxX, maxY) = (width, height, 0, 0);
        for (var i = 0; i < values.Length; i++)
        {
            if (!float.IsNaN(values[i]))
            {
                var (y, x) = Math.DivRem(i, width);
                (minX, minY, maxX, maxY) = (Math.Min(minX, x), Math.Min(minY, y), Math.Max(maxX, x), Math.Max(maxY, y));
            }
        }

        return (left + minX, bottom + minY, left + maxX, bottom + maxY);
    }

    public double? MeanHeight(int x, int y, int size)
    {
        var (sum, count) = (0.0, 0);
        for (var by = y; by < y + size; by++)
        {
            for (var bx = x; bx < x + size; bx++)
            {
                if (At(bx, by) is var value && !float.IsNaN(value))
                {
                    sum += value;
                    count++;
                }
            }
        }

        return count > 0 ? sum / count : null;
    }

    /// <summary>
    /// Die Neigung des Grundes bis <paramref name="depth"/> m Tiefe im Umkreis, in Grad: Die Hälfte der Tiefenmeter ist steiler.
    /// So zählt eine Wand auch dann, wenn davor eine breite flache Bank liegt. <c>null</c>, wenn der Grund überall tiefer liegt.
    /// </summary>
    public double? Steepness(int x, int y, int radius, int depth)
    {
        var slopes = new List<double>();
        for (var by = y - radius; by <= y + radius; by++)
        {
            for (var bx = x - radius; bx <= x + radius; bx++)
            {
                var (west, east, south, north) = (At(bx - 1, by), At(bx + 1, by), At(bx, by - 1), At(bx, by + 1));
                var slope = Math.Sqrt(Math.Pow(east - west, 2) + Math.Pow(north - south, 2)) / (2 * Size);
                if (At(bx, by) > -depth && !double.IsNaN(slope))
                {
                    slopes.Add(slope);
                }
            }
        }

        if (slopes.Count == 0)
        {
            return null;
        }

        slopes.Sort();
        var half = slopes.Sum() / 2;
        var seen = 0.0;
        return double.RadiansToDegrees(Math.Atan(slopes.First(s => (seen += s) >= half)));
    }

    private float At(int x, int y) =>
        x >= left && y >= bottom && x < left + width && y < bottom + height ? values[(y - bottom) * width + x - left] : float.NaN;
}
