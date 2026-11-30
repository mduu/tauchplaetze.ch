using System.Globalization;
using System.IO.Compression;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.CrossCutting.Geo;

namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>Lädt Seegrund und Land für den Ausschnitt eines Platzes.</summary>
internal interface ITerrainSource
{
    /// <summary>Füllt den Ausschnitt mit Seegrund und Land. Gibt den See von swissBATHY3D zurück, <c>null</c>, wenn es dort keinen gibt.</summary>
    Task<string?> Load(TerrainGrid grid, CancellationToken ct);
}

/// <summary>
/// swissBATHY3D und swissALTI3D über die STAC API von swisstopo (OGD, `data-sources.md`, «Höhenraster für die 3D-Ansicht»).
/// Vom ZIP eines Sees (bis 700 MB) lädt die Quelle über HTTP Range nur das Verzeichnis und die Kacheln von 1 km um den Platz.
/// </summary>
internal class SwisstopoTerrainSource(HttpClient http, ILogger<SwisstopoTerrainSource> logger) : ITerrainSource
{
    private const string BathyItems = "api/stac/v0.9/collections/ch.swisstopo.swissbathy3d/items";
    private const string AltiItems = "api/stac/v0.9/collections/ch.swisstopo.swissalti3d/items";
    private const string BathyAsset = ".esriasciigrid.zip";
    private const string AltiAsset = "_2_2056_5728.xyz.zip";

    public async Task<string?> Load(TerrainGrid grid, CancellationToken ct)
    {
        var tiles = grid.Tiles();
        var lake = await ReadLake(grid, tiles, ct);
        if (lake is null || !grid.HasLake)
        {
            return lake;
        }

        foreach (var (e, n) in tiles)
        {
            await ReadLand(grid, e, n, ct);
        }

        return lake;
    }

    /// <remarks>Ein See gilt nur, wenn sein ZIP die Kachel des Platzes enthält. Nahe Seen (Silsersee, Silvaplanersee) haben verschiedene Seehöhen.</remarks>
    private async Task<string?> ReadLake(TerrainGrid grid, IReadOnlyList<(int E, int N)> tiles, CancellationToken ct)
    {
        var (latitude, longitude) = Lv95.ToWgs84(grid.East + TerrainRules.HalfSize, grid.North + TerrainRules.HalfSize);
        var items = await Items(BathyItems, latitude, longitude, 0.005, ct);
        var siteTile = ((grid.East + TerrainRules.HalfSize) / 1000, (grid.North + TerrainRules.HalfSize) / 1000);
        foreach (var (id, href) in items.Select(i => (i.Id, Href: i.Assets.FirstOrDefault(a => a.EndsWith(BathyAsset, StringComparison.Ordinal)))))
        {
            var slug = id.Replace("swissbathy3d_", "", StringComparison.Ordinal);
            if (href is null || !TerrainRules.LakeLevels.ContainsKey(slug))
            {
                continue;
            }

            await using var stream = await HttpRangeStream.Open(http, new Uri(href), ct);
            await using var zip = await ZipArchive.CreateAsync(stream, ZipArchiveMode.Read, leaveOpen: true, entryNameEncoding: null, ct);
            var entries = zip.Entries.Where(entry => tiles.Any(t => entry.Name.EndsWith(TileName(t), StringComparison.Ordinal))).ToList();
            if (!entries.Any(entry => entry.Name.EndsWith(TileName(siteTile), StringComparison.Ordinal)))
            {
                continue;
            }

            foreach (var entry in entries)
            {
                await using var content = await entry.OpenAsync(ct);
                await grid.ReadLakeAscii(content, ct);
            }

            logger.LogInformation("Terrain lake {Lake}: {Tiles} tiles with {Requests} range requests", slug, entries.Count, stream.Requests);
            return slug;
        }

        return null;
    }

    private static string TileName((int E, int N) tile) => $"_{tile.E}_{tile.N}.asc";

    private async Task ReadLand(TerrainGrid grid, int e, int n, CancellationToken ct)
    {
        var (latitude, longitude) = Lv95.ToWgs84(e * 1000 + 500, n * 1000 + 500);
        var href = (await Items(AltiItems, latitude, longitude, 0.0005, ct))
            .Where(i => i.Id.EndsWith($"_{e}-{n}", StringComparison.Ordinal))
            .OrderByDescending(i => i.Id, StringComparer.Ordinal)
            .Select(i => i.Assets.FirstOrDefault(a => a.EndsWith(AltiAsset, StringComparison.Ordinal)))
            .FirstOrDefault(a => a is not null);
        if (href is null)
        {
            logger.LogInformation("Terrain land: no swissALTI3D tile {East}-{North}", e, n);
            return;
        }

        var bytes = await http.GetByteArrayAsync(href, ct);
        await using var zip = await ZipArchive.CreateAsync(new MemoryStream(bytes), ZipArchiveMode.Read, leaveOpen: false, entryNameEncoding: null, ct);
        foreach (var entry in zip.Entries.Where(x => x.Name.EndsWith(".xyz", StringComparison.OrdinalIgnoreCase)))
        {
            await using var content = await entry.OpenAsync(ct);
            grid.ReadLandXyz(content);
        }
    }

    private async Task<IReadOnlyList<(string Id, IReadOnlyList<string> Assets)>> Items(string collection, double latitude, double longitude, double reach, CancellationToken ct)
    {
        var bbox = string.Create(CultureInfo.InvariantCulture, $"{longitude - reach},{latitude - reach},{longitude + reach},{latitude + reach}");
        var json = JsonNode.Parse(await http.GetStringAsync($"{collection}?bbox={bbox}&limit=100", ct))!;
        return [.. json["features"]!.AsArray().Select(f => (
            (string)f!["id"]!,
            (IReadOnlyList<string>)[.. f["assets"]!.AsObject().Select(a => (string?)a.Value?["href"]).OfType<string>()]))];
    }
}
