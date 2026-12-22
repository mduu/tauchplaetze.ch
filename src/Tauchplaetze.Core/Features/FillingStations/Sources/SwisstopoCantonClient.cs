using System.Globalization;
using System.Text.Json;
using Tauchplaetze.Core.Features.Forecasts.Sources;

namespace Tauchplaetze.Core.Features.FillingStations.Sources;

/// <summary>Kanton zu einer Koordinate. <see cref="Code"/> <c>null</c>: ausserhalb der Schweiz.</summary>
internal record CantonAnswer(string? Code);

/// <summary>Kantonsgrenzen von swisstopo über «identify» von geo.admin.ch (`data-sources.md`, «swisstopo»). OGD, ohne Registrierung.</summary>
internal class SwisstopoCantonClient(HttpClient httpClient)
{
    public const string Source = "swisstopo";

    private const string Layer = "ch.swisstopo.swissboundaries3d-kanton-flaeche.fill";

    public Task<SourceResult<CantonAnswer>> GetCanton(double latitude, double longitude, CancellationToken ct)
    {
        var point = string.Create(CultureInfo.InvariantCulture, $"{longitude},{latitude}");
        var url = $"rest/services/api/MapServer/identify?geometryType=esriGeometryPoint&geometry={point}&sr=4326&layers=all:{Layer}&tolerance=0&returnGeometry=false";
        return SourceHttp.Get(httpClient, url, Parse, ct);
    }

    public static CantonAnswer Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var results = document.RootElement.GetProperty("results");
        foreach (var result in results.EnumerateArray())
        {
            if (result.TryGetProperty("attributes", out var attributes)
                && attributes.TryGetProperty("ak", out var code)
                && code.GetString() is { Length: 2 } canton)
            {
                return new CantonAnswer(canton.ToUpperInvariant());
            }
        }

        return new CantonAnswer(null);
    }
}
