using System.Text.Json;
using Tauchplaetze.Core.CrossCutting.Storage;
using Tauchplaetze.Core.Features.Forecasts.Sources;

namespace Tauchplaetze.Core.Features.Forecasts;

/// <summary>
/// Status eines Calls im Lauf, als JSON in `ForecastRun.SourceStatus`. <see cref="Reused"/>: Die Antwort kam ohne Call aus den Rohdaten
/// (`forecast.md`, «Seemodell wiederverwenden»). In älteren Läufen fehlt das Feld und gilt als <c>false</c>.
/// </summary>
internal record SourceCallStatus(string Source, string Key, bool Ok, int? StatusCode, string? Error, long DurationMs, bool Reused = false);

/// <summary>Legt jede Antwort unverändert in Blob Storage ab und merkt sich den Status jedes Calls eines Laufs.</summary>
internal class SourceRecorder(IRawDataStore rawData, string runPath)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly List<SourceCallStatus> calls = [];

    /// <summary>Ein Call scheiterte, dessen Daten dem Lauf fehlen.</summary>
    public bool AnyFailed { get; private set; }

    /// <summary>Calls an die Quellen. Wiederverwendete Antworten zählen nicht.</summary>
    public int Count => calls.Count(c => !c.Reused);

    /// <summary>Der Status des letzten Calls. <c>null</c> vor dem ersten.</summary>
    public SourceCallStatus? LastCall => calls.Count > 0 ? calls[^1] : null;

    public string StatusJson => JsonSerializer.Serialize(calls, JsonOptions);

    /// <param name="optional">Der Call spart nur Arbeit. Sein Fehler steht im Status, macht den Lauf aber nicht zum Teilerfolg.</param>
    public async Task<T?> Record<T>(string source, string key, Task<SourceResult<T>> call, CancellationToken ct, string extension = "json", bool optional = false)
        where T : class
    {
        var result = await call;
        var response = result.Response;
        calls.Add(new SourceCallStatus(source, key, response.IsSuccess, response.StatusCode, response.Error, (long)response.Duration.TotalMilliseconds));
        AnyFailed |= !response.IsSuccess && !optional;

        if (response.Body is { } body)
        {
            await rawData.Save($"{runPath}/{source}/{key}.{extension}", body, ct);
        }

        return result.Value;
    }

    /// <summary>Legt eine Antwort, die ohne Call aus den Rohdaten kommt, im Ordner des Laufs ab. So bleibt jeder Lauf für sich neu berechenbar.</summary>
    public async Task Reuse(string source, string key, string body, CancellationToken ct)
    {
        calls.Add(new SourceCallStatus(source, key, true, null, null, 0, Reused: true));
        await rawData.Save($"{runPath}/{source}/{key}.json", body, ct);
    }

    /// <summary>Legt eine Beilage zu den Rohdaten ab, etwa welche Punkte ein gebündelter Call abfragte. Zählt nicht als Call.</summary>
    public Task Attach(string source, string key, string body, CancellationToken ct) =>
        rawData.Save($"{runPath}/{source}/{key}.json", body, ct);
}
