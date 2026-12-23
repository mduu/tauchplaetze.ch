using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.CrossCutting.Locks;
using Tauchplaetze.Core.CrossCutting.Mail;
using Tauchplaetze.Core.CrossCutting.Mail.Queue;
using Tauchplaetze.Core.CrossCutting.Storage;
using Tauchplaetze.Core.Features.Terrain;
using Tauchplaetze.Core.Features.Translations;
using Tauchplaetze.Core.Tests.Features.Forecasts;

namespace Tauchplaetze.Core.Tests.Sql;

/// <summary>Eine feste Uhr. Die Testdaten der Quellen stammen vom 17.10.2026.</summary>
internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTimeOffset SpikeDay = new(2026, 10, 17, 10, 0, 0, TimeSpan.Zero);

    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class InMemoryRawDataStore : IRawDataStore
{
    public ConcurrentDictionary<string, string> Files { get; } = new();

    /// <summary>Speichern unter diesem Pfad wirft, etwa wenn Blob Storage ausfällt.</summary>
    public string? FailingPrefix { get; set; }

    public Task Save(string path, string content, CancellationToken ct)
    {
        if (FailingPrefix is { } prefix && path.StartsWith(prefix, StringComparison.Ordinal))
        {
            throw new IOException($"Raw data store unavailable: {path}");
        }

        Files[path] = content;
        return Task.CompletedTask;
    }

    public Task<string?> Load(string path, CancellationToken ct) => Task.FromResult(Files.GetValueOrDefault(path));
}

internal sealed class InMemoryRunLock : IRunLock
{
    private readonly ConcurrentDictionary<string, byte> held = new();

    public Task<IAsyncDisposable?> TryAcquire(string name, CancellationToken ct) =>
        Task.FromResult<IAsyncDisposable?>(held.TryAdd(name, 0) ? new Release(() => held.TryRemove(name, out _)) : null);

    private sealed class Release(Action release) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            release();
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>Antwortet mit den echten Antworten aus `TestData`. Unbekannte Anfragen ergeben 404. <see cref="Failing"/> lässt eine Quelle scheitern.</summary>
internal sealed class FakeSources : HttpMessageHandler
{
    private static readonly (string UrlPart, string Source, string File)[] Routes =
    [
        ("simulations/metadata", "alplakes", "metadata-3d-20261019.json"),
        ("simulations/depthtime/", "alplakes", "depthtime-delft3d-flow-zurich.json"),
        ("simulations/1d/depthtime/", "alplakes", "depthtime-1d-simstrat-upperzurich.json"),
        ("/Zsd_lee/", "alplakes", "rs-timeseries-zurich-sentinel3-Zsd_lee-w1.json"),
        ("/chla/", "alplakes", "rs-timeseries-zurich-sentinel3-chla-w1.json"),
        ("/Z490/47.2846/8.6080/", "alplakes", "rs-timeseries-zurich-sentinel2-Z490-50m-w2.json"),
        ("/Z490/", "alplakes", "rs-timeseries-zurich-sentinel2-Z490-w2.json"),
        ("remotesensing/metadata", "alplakes", "rs-metadata-summary.json"),
        ("models=meteoswiss_icon_ch1", "open-meteo", "forecast-meteoswiss_icon_ch1.json"),
        ("models=meteoswiss_icon_ch2", "open-meteo", "forecast-meteoswiss_icon_ch2.json"),
        ("models=icon_seamless", "open-meteo", "forecast-icon_seamless.json"),
        ("parameters=flow", "hydro", "daterange-2104-flow.json"),
        ("MapServer/identify", "swisstopo", "identify-canton-zh.json"),
    ];

    public ConcurrentBag<string> Requests { get; } = [];

    /// <summary>Inhalt gesendeter Anfragen mit Body, etwa die Meldungen an IndexNow.</summary>
    public ConcurrentBag<(string Url, string Body)> Posts { get; } = [];

    public string? Failing { get; set; }

    /// <summary>Läuft bei jeder Anfrage, etwa um einen Lauf mitten im Abruf abzubrechen.</summary>
    public Action<string>? OnRequest { get; set; }

    /// <summary>Statuscodes, die für einen Teil der URL statt einer Antwort gelten, etwa 503 für einen Ausfall.</summary>
    public ConcurrentDictionary<string, HttpStatusCode> Statuses { get; } = new();

    /// <summary>Antworten, die für einen Teil der URL statt der Datei aus `TestData` gelten.</summary>
    public ConcurrentDictionary<string, string> Overrides { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();
        Requests.Add(url);
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        if (body is not null)
        {
            Posts.Add((url, body));
        }

        OnRequest?.Invoke(url);
        return Answer(url, body);
    }

    /// <summary>Karten des SUSV nach Thema und Sprache, Schlüssel wie die Datei: `restriction-de`. Ersetzt die Datei aus `TestData/susv`.</summary>
    public ConcurrentDictionary<string, string> SusvMaps { get; } = new();

    private static readonly Dictionary<string, string> SusvTopics = new()
    {
        ["15547"] = "restriction",
        ["12630"] = "defibrillator",
        ["12629"] = "mobiletoilet",
        ["12628"] = "supportproject",
        ["70259"] = "inclusivesite",
        ["15726"] = "fillingstation",
    };

    private HttpResponseMessage Answer(string url, string? body)
    {
        if (Statuses.FirstOrDefault(o => url.Contains(o.Key, StringComparison.Ordinal)) is { Key: not null, Value: var status })
        {
            return new HttpResponseMessage(status) { Content = new StringContent("unavailable") };
        }

        if (Overrides.FirstOrDefault(o => url.Contains(o.Key, StringComparison.Ordinal)) is { Value: { } overridden })
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(overridden) };
        }

        if (url.StartsWith("https://susv.ch/", StringComparison.Ordinal))
        {
            return Susv(url, body);
        }

        var route = Routes.FirstOrDefault(r => url.Contains(r.UrlPart, StringComparison.Ordinal));
        if (route.File is null || (Failing is { } failing && url.Contains(failing, StringComparison.Ordinal)))
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("not found") };
        }

        var answer = TestData.Read(route.Source, route.File);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(ForEachPoint(url, answer)) };
    }

    /// <summary>Eine Karte nach Filter und Sprache aus dem Body, eine Detailseite nach der Nummer im Dateinamen. Sonst 404.</summary>
    private HttpResponseMessage Susv(string url, string? body)
    {
        if (url.Contains("api/v1/map-result", StringComparison.Ordinal) && body is not null)
        {
            using var request = System.Text.Json.JsonDocument.Parse(body);
            var filter = request.RootElement.GetProperty("mapFilter")[0].GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture);
            var key = $"{SusvTopics[filter]}-{request.RootElement.GetProperty("lang").GetString()}";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(SusvMaps.TryGetValue(key, out var map) ? map : TestData.Read("susv", $"map-{key}.json")) };
        }

        var page = url switch
        {
            _ when url.EndsWith("/de/arth-tauchplatz-strick/", StringComparison.Ordinal) => "detail-49178-de.html",
            _ when url.EndsWith("/fr/arth-site-de-plongee-strick/", StringComparison.Ordinal) => "detail-49178-fr.html",
            _ => null,
        };
        return page is null
            ? new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("not found") }
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(TestData.Read("susv", page)) };
    }

    /// <summary>Open-Meteo antwortet bei mehreren Punkten mit einer Liste: dieselbe Antwort pro Punkt.</summary>
    private static string ForEachPoint(string url, string body)
    {
        var query = System.Web.HttpUtility.ParseQueryString(new Uri(url).Query);
        var points = query["latitude"]?.Split(',').Length ?? 1;
        return points > 1 ? $"[{string.Join(',', Enumerable.Repeat(body, points))}]" : body;
    }
}

internal sealed class InMemoryMailSender : IMailSender
{
    public ConcurrentQueue<MailMessage> Sent { get; } = new();

    public Task Send(MailMessage message, CancellationToken ct)
    {
        Sent.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>Der Link des Knopfs in der letzten Mail an <paramref name="to"/>: der erste Link im Text, vor dem Fuss.</summary>
    public string LinkTo(string to) =>
        Sent.Last(m => m.To == to).Body.Split('\n').First(line => line.StartsWith("https://", StringComparison.Ordinal)).Trim();
}

/// <summary>Mail-Queue im Speicher. Sichtbarkeit und Versuche wie bei Storage Queues, die Zeit kommt von <see cref="FixedTime"/>.</summary>
internal sealed class InMemoryMailQueue(TimeProvider time) : IMailQueue
{
    private readonly List<Entry> main = [];

    private readonly List<Entry> dead = [];

    public bool Failing { get; set; }

    /// <summary>Löschen scheitert wie bei einem abgelaufenen Pop Receipt.</summary>
    public bool DeleteFails { get; set; }

    public IReadOnlyList<string> Waiting => [.. main.Select(e => e.Body)];

    public IReadOnlyList<string> DeadLetters => [.. dead.Select(e => e.Body)];

    /// <summary>Wann die wartenden Mails wieder sichtbar werden.</summary>
    public IReadOnlyList<DateTimeOffset> VisibleAt => [.. main.Select(e => e.VisibleAt)];

    /// <summary>Wie oft die wartenden Mails schon empfangen wurden.</summary>
    public IReadOnlyList<long> Attempts => [.. main.Select(e => e.DequeueCount)];

    public void Clear()
    {
        main.Clear();
        dead.Clear();
        Failing = false;
        DeleteFails = false;
    }

    public Task EnsureCreated(CancellationToken ct) => Task.CompletedTask;

    public Task Enqueue(string body, CancellationToken ct)
    {
        if (Failing)
        {
            throw new InvalidOperationException("Queue nicht erreichbar.");
        }

        main.Add(new Entry(body, time.GetUtcNow()));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<QueuedMessage>> Receive(int max, TimeSpan visibility, CancellationToken ct) => Task.FromResult(Take(main, max, visibility));

    public Task Delete(QueuedMessage message, CancellationToken ct) =>
        DeleteFails ? throw new Azure.RequestFailedException(404, "Pop receipt mismatch", "PopReceiptMismatch", null) : Remove(main, message);

    public Task Postpone(QueuedMessage message, TimeSpan delay, CancellationToken ct)
    {
        Find(main, message).VisibleAt = time.GetUtcNow() + delay;
        return Task.CompletedTask;
    }

    public Task DeadLetter(string body, CancellationToken ct)
    {
        dead.Add(new Entry(body, time.GetUtcNow()));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<QueuedMessage>> ReceiveDeadLetters(int max, TimeSpan visibility, CancellationToken ct) => Task.FromResult(Take(dead, max, visibility));

    public Task DeleteDeadLetter(QueuedMessage message, CancellationToken ct) => Remove(dead, message);

    /// <summary>Wie Azure: Eine freigegebene Nachricht verliert ihren Platz in der Reihenfolge, sie kommt ans Ende.</summary>
    public Task ReleaseDeadLetter(QueuedMessage message, CancellationToken ct)
    {
        var entry = Find(dead, message);
        entry.VisibleAt = time.GetUtcNow();
        dead.Remove(entry);
        dead.Add(entry);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> PeekDeadLetters(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<string>>([.. dead.Where(e => e.VisibleAt <= time.GetUtcNow()).Take(32).Select(e => e.Body)]);

    public Task<MailQueueCounts> Counts(CancellationToken ct) => Task.FromResult(new MailQueueCounts(main.Count, dead.Count));

    private IReadOnlyList<QueuedMessage> Take(List<Entry> entries, int max, TimeSpan visibility)
    {
        var now = time.GetUtcNow();
        return [.. entries.Where(e => e.VisibleAt <= now).Take(max).Select(e =>
        {
            e.VisibleAt = now + visibility;
            e.DequeueCount++;
            e.PopReceipt = Guid.NewGuid().ToString();
            return new QueuedMessage(e.Id, e.PopReceipt, e.Body, e.DequeueCount);
        })];
    }

    private static Entry Find(List<Entry> entries, QueuedMessage message) =>
        entries.Single(e => e.Id == message.Id && e.PopReceipt == message.PopReceipt);

    private static Task Remove(List<Entry> entries, QueuedMessage message)
    {
        entries.Remove(Find(entries, message));
        return Task.CompletedTask;
    }

    private sealed class Entry(string body, DateTimeOffset visibleAt)
    {
        public string Id { get; } = Guid.NewGuid().ToString();

        public string Body { get; } = body;

        public DateTimeOffset VisibleAt { get; set; } = visibleAt;

        public long DequeueCount { get; set; }

        public string PopReceipt { get; set; } = "";
    }
}

/// <summary>Sender, der bei <see cref="Failing"/> eine Exception wirft, sonst wie <see cref="InMemoryMailSender"/>.</summary>
internal sealed class FlakyMailSender : IMailSender
{
    public ConcurrentQueue<MailMessage> Sent { get; } = new();

    public Exception? Failing { get; set; }

    public Task Send(MailMessage message, CancellationToken ct)
    {
        if (Failing is { } failing)
        {
            throw failing;
        }

        Sent.Enqueue(message);
        return Task.CompletedTask;
    }
}

/// <summary>Übersetzt ohne Claude API: hängt die Zielsprache an jede Zeile, das Markdown bleibt. <see cref="Translate"/> ersetzt das, etwa für kaputtes Markdown.</summary>
internal sealed class FakeTranslator : ITextTranslator
{
    public const int TokensPerCall = 1000;

    public int Calls { get; private set; }

    public Func<string, string, string>? Translate { get; set; }

    public string Version => "fake/1";

    Task<TranslatorReply> ITextTranslator.Translate(string sourceCulture, string targetCulture, IReadOnlyDictionary<string, string> fields, CancellationToken ct)
    {
        Calls++;
        var translate = Translate ?? ((text, target) => string.Join('\n', text.Split('\n').Select(line => line.Length == 0 ? line : $"{line} ({target})")));
        return Task.FromResult(new TranslatorReply(fields.ToDictionary(f => f.Key, f => translate(f.Value, targetCulture)), TokensPerCall, TokensPerCall));
    }

    public void Reset()
    {
        Calls = 0;
        Translate = null;
    }
}

/// <summary>Sammelt die Logzeilen, mit dem Trace-Kontext zum Zeitpunkt des Schreibens.</summary>
internal sealed class CollectingLogger : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<(string Category, string Message, bool InTrace)> entries = new();

    public IReadOnlyList<(string Category, string Message, bool InTrace)> Entries => [.. entries];

    public ILogger CreateLogger(string categoryName) => new Category(this, categoryName);

    public void Clear() => entries.Clear();

    public void Dispose()
    {
    }

    IDisposable? ILogger.BeginScope<TState>(TState state) => null;

    bool ILogger.IsEnabled(LogLevel logLevel) => true;

    void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
    }

    private sealed class Category(CollectingLogger owner, string name) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            owner.entries.Enqueue((name, formatter(state, exception), System.Diagnostics.Activity.Current is not null));
    }
}

/// <summary>Seegrund ohne swisstopo: jeder Punkt des Ausschnitts liegt 20 m unter dem Spiegel von <see cref="Lake"/>.</summary>
internal sealed class FakeTerrainSource : ITerrainSource
{
    public string? Lake { get; set; } = "zuerichsee";

    public bool Failing { get; set; }

    public Task<string?> Load(TerrainGrid grid, CancellationToken ct)
    {
        if (Failing)
        {
            throw new HttpRequestException("swisstopo nicht erreichbar");
        }

        if (Lake is { } lake)
        {
            for (var e = 0; e < TerrainRules.Points; e++)
            {
                for (var n = 0; n < TerrainRules.Points; n++)
                {
                    grid.AddLake(grid.East + e * TerrainRules.Cell, grid.North + n * TerrainRules.Cell, TerrainRules.LakeLevels[lake] - 20, 1);
                }
            }
        }

        return Task.FromResult(Lake);
    }

    public void Reset()
    {
        (Lake, Failing) = ("zuerichsee", false);
    }
}

internal sealed class InMemoryTerrainStore : ITerrainStore
{
    public System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> Files { get; } = new();

    public Task Save(string file, byte[] content, CancellationToken ct)
    {
        Files[file] = content;
        return Task.CompletedTask;
    }

    public Task<byte[]?> Load(string file, CancellationToken ct) => Task.FromResult(Files.GetValueOrDefault(file));

    public Task Delete(string file, CancellationToken ct)
    {
        Files.TryRemove(file, out _);
        return Task.CompletedTask;
    }
}

/// <summary>Merkt sich jeden SQL-Befehl, der Daten liest. Für Regeln zur Last auf der Datenbank.</summary>
internal sealed class QueryLog : DbCommandInterceptor
{
    private readonly ConcurrentQueue<string> commands = new();

    /// <summary>So viele Befehle lasen aus der Tabelle <paramref name="table"/>.</summary>
    public int From(string table) => commands.Count(c => c.Contains($"FROM [{table}]", StringComparison.Ordinal));

    public void Clear() => commands.Clear();

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        commands.Enqueue(command.CommandText);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        commands.Enqueue(command.CommandText);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
