using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Features.Terrain;

namespace Tauchplaetze.Core.Tests.Features.Terrain;

/// <remarks>swisstopo als Double: STAC-Suche und ZIP-Dateien der Seen aus dem Speicher.</remarks>
public class SwisstopoTerrainSourceTests
{
    private static readonly (int E, int N) SiteTile = (2700, 1200);
    private static readonly (int E, int N) NeighbourTile = (2699, 1200);

    [Fact]
    public async Task Es_gilt_nur_der_See_dessen_Paket_die_Kachel_des_Platzes_enthaelt()
    {
        // Arrange
        var swisstopo = new FakeSwisstopo(rangeSupport: true)
        {
            Lakes = { ["silsersee"] = [NeighbourTile], ["silvaplanersee"] = [NeighbourTile, SiteTile] },
        };

        // Act
        var lake = await Source(swisstopo).Load(Grid(), CancellationToken.None);

        // Assert
        Assert.Equal("silvaplanersee", lake);
    }

    [Fact]
    public async Task Ohne_HTTP_Range_bricht_die_Quelle_ab_statt_das_ganze_Paket_zu_laden()
    {
        // Arrange
        var swisstopo = new FakeSwisstopo(rangeSupport: false)
        {
            Lakes = { ["silvaplanersee"] = [SiteTile] },
        };

        // Act
        var load = () => Source(swisstopo).Load(Grid(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(load);
    }

    private static TerrainGrid Grid()
    {
        var (latitude, longitude) = Lv95.ToWgs84(SiteTile.E * 1000 + 100, SiteTile.N * 1000 + 100);
        return TerrainGrid.Around(latitude, longitude);
    }

    private static SwisstopoTerrainSource Source(FakeSwisstopo swisstopo) =>
        new(new HttpClient(swisstopo) { BaseAddress = new Uri("https://data.geo.admin.ch/") }, NullLogger<SwisstopoTerrainSource>.Instance);

    private sealed class FakeSwisstopo(bool rangeSupport) : HttpMessageHandler
    {
        public Dictionary<string, (int E, int N)[]> Lakes { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            if (url.Contains("swissbathy3d/items", StringComparison.Ordinal))
            {
                var features = Lakes.Keys.Select(lake => "{\"id\":\"swissbathy3d_" + lake + "\",\"assets\":{\"grid\":{\"href\":\"https://files.test/" + lake + ".esriasciigrid.zip\"}}}");
                return Json("{\"features\":[" + string.Join(',', features) + "]}");
            }

            if (url.Contains("swissalti3d/items", StringComparison.Ordinal))
            {
                return Json("""{"features":[]}""");
            }

            var zip = Zip(Lakes[request.RequestUri.Segments[^1].Split('.')[0]]);
            if (!rangeSupport || request.Headers.Range?.Ranges.SingleOrDefault() is not { From: { } from, To: { } to })
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(zip) });
            }

            var end = Math.Min(to, zip.Length - 1);
            var content = new ByteArrayContent(zip[(int)from..(int)(end + 1)]);
            content.Headers.ContentRange = new ContentRangeHeaderValue(from, end, zip.Length);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = content });
        }

        private static Task<HttpResponseMessage> Json(string json) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

        private static byte[] Zip((int E, int N)[] tiles)
        {
            using var buffer = new MemoryStream();
            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var (e, n) in tiles)
                {
                    using var writer = new StreamWriter(zip.CreateEntry($"swissbathy3d_{e}_{n}.asc").Open(), Encoding.ASCII);
                    writer.Write($"ncols 10\nnrows 10\nxllcorner {e * 1000}\nyllcorner {n * 1000}\ncellsize 100\nNODATA_value -9999\n");
                    for (var row = 0; row < 10; row++)
                    {
                        writer.Write(string.Join(' ', Enumerable.Repeat("1770", 10)) + "\n");
                    }
                }
            }

            return buffer.ToArray();
        }
    }
}
