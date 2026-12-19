using System.Text.Json.Nodes;
using NetTopologySuite.Geometries;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.CrossCutting.Storage;

namespace Tauchplaetze.Core.Features.Forecasts.Sources.Alplakes;

/// <summary>Der letzte durchgekommene Lauf: der Ordner seiner Rohdaten, und ob er vom selben Schweizer Tag ist.</summary>
internal record PreviousRun(string RawDataPath, bool SameDay);

/// <summary>
/// Holt die Profile des 3D-Modells für einen Lauf und spart Calls (`forecast.md`, «Seemodell wiederverwenden»):
/// Hat das Modell eines Sees seit dem letzten Lauf von heute keinen neuen Stand, gilt dessen Antwort.
/// Liegen zwei Punkte in derselben Gitterzelle, genügt ein Call. Die Zelle eines Punkts kennt der Lauf aus der Antwort des letzten Laufs.
/// </summary>
internal class ModelProfiles(AlplakesClient alplakes, IRawDataStore rawData, PreviousRun? previous, ModelStates? current, ModelStates? earlier)
{
    /// <summary>So genau muss die Distanz in der früheren Antwort zum Punkt von heute passen. Sonst gehörte sie zu einem anderen Punkt, etwa nach einer verschobenen Koordinate.</summary>
    private const double ToleranceMeters = 5;

    private readonly Dictionary<string, string> bodiesByCell = [];

    public async Task<DepthTimeSeries?> Get(
        string model, string lake, DateTimeOffset start, DateTimeOffset end, double latitude, double longitude, string key, SourceRecorder recorder, CancellationToken ct)
    {
        if (await Known(key, latitude, longitude, ct) is var (knownBody, known))
        {
            var cell = CellKey(model, lake, known.GridPoint!);
            if (previous!.SameDay && current is not null && current.SameAs(earlier, model, lake))
            {
                bodiesByCell[cell] = knownBody;
                await recorder.Reuse(AlplakesClient.Source, key, knownBody, ct);
                return known;
            }

            if (bodiesByCell.TryGetValue(cell, out var sameCell))
            {
                var shared = WithDistance(sameCell, known.DistanceToGridPoint!.Value);
                await recorder.Reuse(AlplakesClient.Source, key, shared, ct);
                return DepthTimeSeries.Parse3d(shared);
            }
        }

        var result = await alplakes.GetDepthTime(model, lake, start, end, latitude, longitude, ct);
        var series = await recorder.Record(AlplakesClient.Source, key, Task.FromResult(result), ct);
        if (series?.GridPoint is { } fetched && result.Response.Body is { } body)
        {
            bodiesByCell[CellKey(model, lake, fetched)] = body;
        }

        return series;
    }

    /// <summary>Die Antwort des letzten Laufs für denselben Schlüssel, wenn sie zum Punkt von heute gehört.</summary>
    private async Task<(string Body, DepthTimeSeries Series)?> Known(string key, double latitude, double longitude, CancellationToken ct)
    {
        if (previous is null
            || await rawData.Load($"{previous.RawDataPath}/{AlplakesClient.Source}/{key}.json", ct) is not { } body
            || DepthTimeSeries.TryParse3d(body) is not { GridPoint: { } cell, DistanceToGridPoint: { } distance } series)
        {
            return null;
        }

        var requested = new Point(Math.Round(longitude, 4), Math.Round(latitude, 4));
        var meters = Distance.Km(requested, new Point(cell.Longitude, cell.Latitude)) * 1000;
        return Math.Abs(meters - distance) <= ToleranceMeters ? (body, series) : null;
    }

    /// <summary>Die Antwort eines anderen Punkts der Zelle mit der Distanz des eigenen Punkts. Sonst erkennt der nächste Lauf sie nicht als Antwort dieses Punkts (<see cref="Known"/>).</summary>
    private static string WithDistance(string body, double meters)
    {
        var root = JsonNode.Parse(body)!;
        if (root["distance"] is JsonObject distance)
        {
            distance["data"] = meters;
        }
        else
        {
            root["distance"] = meters;
        }

        return root.ToJsonString();
    }

    private static string CellKey(string model, string lake, GridPoint cell) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{model}/{lake}/{cell.Latitude:0.000000}/{cell.Longitude:0.000000}");
}
