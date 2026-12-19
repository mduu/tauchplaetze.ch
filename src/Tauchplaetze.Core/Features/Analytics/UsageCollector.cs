using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Tauchplaetze.Core.CrossCutting.Hosting;
using Tauchplaetze.Core.CrossCutting.Time;

namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>
/// Sammelt die Zählung im Arbeitsspeicher, bis der Flush sie in die Datenbank schreibt (Story 011, «Wie gezählt wird»).
/// Besucher zählen über einen Hash aus Salz, Client und User-Agent. Das Salz entsteht jeden Schweizer Kalendertag neu und verlässt den Prozess nie.
/// Anfragen mit 404 sind nie Seitenaufrufe: Menschen zählen pro Pfad, Bots und Scanner nur im Tageszähler <see cref="DayCounts.BotNotFound"/>.
/// </summary>
internal sealed class UsageCollector
{
    private readonly Lock gate = new();

    private readonly HashSet<UInt128> visitors = [];

    private readonly HashSet<string> notFoundPaths = [];

    private readonly HashSet<string> sources = [];

    private readonly HashSet<PageHit> pages = [];

    private Dictionary<DateOnly, DayCounts> pending = [];

    private DateOnly day;

    private byte[] salt = [];

    private int failedFlushes;

    public void Record(PageRequest request, DateTimeOffset at)
    {
        if (request.IsAdmin)
        {
            return;
        }

        var bot = BotDetector.Detect(request.UserAgent);
        if (request.StatusCode == 404)
        {
            RecordNotFound(request, bot, at);
            return;
        }

        if (request.StatusCode != 200 || PageClassifier.Classify(request.Path) is not { } page)
        {
            return;
        }

        if (bot is not null)
        {
            lock (gate)
            {
                var counts = Today(at);
                counts.BotHits++;
                counts.Bots[bot] = counts.Bots.GetValueOrDefault(bot) + 1;
                counts.MinuteOf(at).BotHits++;
            }

            return;
        }

        if (request.AcceptsHtml)
        {
            RecordPageView(request, page, at);
        }
    }

    /// <summary>Zählt jede Antwort der App für die Fehlerquote (Story 012). Ein Status ab 500 ist ein Fehler.</summary>
    public void RecordResponse(int statusCode, DateTimeOffset at)
    {
        lock (gate)
        {
            var minute = Today(at).MinuteOf(at);
            minute.Requests++;
            if (statusCode >= 500)
            {
                minute.Errors++;
            }
        }
    }

    /// <summary>Nimmt alle gesammelten Zahlen heraus. Die Besucher des laufenden Tages bleiben bekannt, damit sie nicht doppelt zählen.</summary>
    public IReadOnlyList<DayCounts> TakeBatch()
    {
        lock (gate)
        {
            var batch = pending.Values.OrderBy(d => d.Date).ToList();
            pending = [];
            return batch;
        }
    }

    /// <summary>Legt einen Batch zurück, den der Flush nicht geschrieben hat. Der nächste Flush versucht es wieder.</summary>
    public void Restore(IReadOnlyList<DayCounts> batch)
    {
        lock (gate)
        {
            foreach (var counts in batch)
            {
                pending[counts.Date] = pending.TryGetValue(counts.Date, out var newer) ? counts.Add(newer) : counts;
            }
        }
    }

    /// <summary>
    /// Meldet einen gescheiterten Flush und legt den Batch zurück.
    /// Beim <see cref="AnalyticsRules.FlushAttempts"/>. Fehlversuch in Folge verwirft er den Batch und gibt <c>false</c> zurück. Zahlen seit dem Batch bleiben.
    /// </summary>
    public bool Failed(IReadOnlyList<DayCounts> batch)
    {
        lock (gate)
        {
            if (++failedFlushes >= AnalyticsRules.FlushAttempts)
            {
                failedFlushes = 0;
                return false;
            }
        }

        Restore(batch);
        return true;
    }

    /// <summary>Meldet einen erfolgreichen Flush. Die Fehlversuche zählen wieder ab null.</summary>
    public void Written()
    {
        lock (gate)
        {
            failedFlushes = 0;
        }
    }

    /// <summary>Vergisst alles, auch die Besucher des laufenden Tages. Für Tests.</summary>
    internal void Reset()
    {
        lock (gate)
        {
            pending = [];
            failedFlushes = 0;
            StartDay(default);
        }
    }

    private void RecordNotFound(PageRequest request, string? bot, DateTimeOffset at)
    {
        if (PageClassifier.IsIgnored(request.Path) || (bot is null && !request.AcceptsHtml))
        {
            return;
        }

        var path = NotFoundPath(request.Path);
        lock (gate)
        {
            var counts = Today(at);
            if (bot is not null || PageClassifier.IsProbe(path))
            {
                counts.BotNotFound++;
                counts.MinuteOf(at).BotNotFound++;
                return;
            }

            counts.MinuteOf(at).NotFound++;

            if (notFoundPaths.Contains(path) || (notFoundPaths.Count < AnalyticsRules.NotFoundPathsPerDay && notFoundPaths.Add(path)))
            {
                counts.NotFound[path] = counts.NotFound.GetValueOrDefault(path) + 1;
            }
        }
    }

    /// <remarks>SQL Server vergleicht Pfade ohne Gross- und Kleinschreibung und ohne Leerzeichen am Ende. Der Collector tut es gleich.</remarks>
    private static string NotFoundPath(string path) => AnalyticsRules.Truncate(path.ToLowerInvariant(), AnalyticsRules.PathLength).TrimEnd();

    private void RecordPageView(PageRequest request, PageHit page, DateTimeOffset at)
    {
        lock (gate)
        {
            var counts = Today(at);
            var minute = counts.MinuteOf(at);
            var hour = counts.HourOf(at);
            counts.PageViews++;
            minute.PageViews++;
            hour.PageViews++;
            if (!pages.Contains(page) && (pages.Count >= AnalyticsRules.PagesPerDay || !pages.Add(page)))
            {
                page = page with { Kind = PageKind.Other, Key = "" };
            }

            counts.Pages[page] = counts.Pages.GetValueOrDefault(page) + 1;
            if (visitors.Count >= AnalyticsRules.VisitorsPerDay || !visitors.Add(VisitorHash(request)))
            {
                return;
            }

            counts.Visitors++;
            minute.Visitors++;
            hour.Visitors++;
            var source = Source(request);
            counts.Sources[source] = counts.Sources.GetValueOrDefault(source) + 1;
            hour.Sources[source] = hour.Sources.GetValueOrDefault(source) + 1;
            var device = DeviceDetector.Detect(request.UserAgent);
            counts.Devices[device] = counts.Devices.GetValueOrDefault(device) + 1;
        }
    }

    private string Source(PageRequest request)
    {
        var source = SourceClassifier.Classify(request.Referer, request.UtmSource, request.Host);
        return sources.Contains(source) || (sources.Count < AnalyticsRules.SourcesPerDay && sources.Add(source)) ? source : SourceClassifier.Other;
    }

    private DayCounts Today(DateTimeOffset at)
    {
        var date = SwissTime.DayOf(at);
        if (salt.Length == 0 || date > day)
        {
            StartDay(date);
        }

        if (!pending.TryGetValue(day, out var counts))
        {
            counts = new DayCounts(day);
            pending[day] = counts;
        }

        return counts;
    }

    private void StartDay(DateOnly date)
    {
        day = date;
        salt = RandomNumberGenerator.GetBytes(32);
        visitors.Clear();
        notFoundPaths.Clear();
        sources.Clear();
        pages.Clear();
    }

    private UInt128 VisitorHash(PageRequest request)
    {
        var input = Encoding.UTF8.GetBytes($"{request.Client}\n{request.UserAgent}");
        var hash = SHA256.HashData([.. salt, .. input]);
        return BinaryPrimitives.ReadUInt128LittleEndian(hash);
    }
}

/// <summary>Die Zahlen eines Schweizer Kalendertags seit dem letzten Flush. Alle Werte sind Zuwächse.</summary>
internal sealed class DayCounts(DateOnly date)
{
    public DateOnly Date { get; } = date;

    public int Visitors { get; set; }

    public int PageViews { get; set; }

    public int BotHits { get; set; }

    public int BotNotFound { get; set; }

    public Dictionary<PageHit, int> Pages { get; } = [];

    public Dictionary<string, int> Sources { get; } = [];

    public Dictionary<DeviceClass, int> Devices { get; } = [];

    public Dictionary<string, int> Bots { get; } = [];

    public Dictionary<string, int> NotFound { get; } = [];

    /// <summary>Pro Minute in UTC, für die Live-Ansicht (Story 012).</summary>
    public Dictionary<DateTime, MinuteCounts> Minutes { get; } = [];

    /// <summary>Pro Stunde Schweizer Zeit (0–23), für den Verlauf des Tages (Story 012).</summary>
    public Dictionary<int, HourCounts> Hours { get; } = [];

    public MinuteCounts MinuteOf(DateTimeOffset at)
    {
        var utc = at.UtcDateTime;
        var key = new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, 0, DateTimeKind.Utc);
        if (!Minutes.TryGetValue(key, out var minute))
        {
            minute = new MinuteCounts();
            Minutes[key] = minute;
        }

        return minute;
    }

    public HourCounts HourOf(DateTimeOffset at)
    {
        var key = SwissTime.TimeOf(at).Hour;
        if (!Hours.TryGetValue(key, out var hour))
        {
            hour = new HourCounts();
            Hours[key] = hour;
        }

        return hour;
    }

    public DayCounts Add(DayCounts other)
    {
        Visitors += other.Visitors;
        PageViews += other.PageViews;
        BotHits += other.BotHits;
        BotNotFound += other.BotNotFound;
        Merge(Pages, other.Pages);
        Merge(Sources, other.Sources);
        Merge(Devices, other.Devices);
        Merge(Bots, other.Bots);
        Merge(NotFound, other.NotFound);
        foreach (var (key, minute) in other.Minutes)
        {
            Minutes[key] = Minutes.TryGetValue(key, out var mine) ? mine.Add(minute) : minute;
        }

        foreach (var (key, hour) in other.Hours)
        {
            Hours[key] = Hours.TryGetValue(key, out var mine) ? mine.Add(hour) : hour;
        }

        return this;
    }

    internal static void Merge<TKey>(Dictionary<TKey, int> target, Dictionary<TKey, int> source) where TKey : notnull
    {
        foreach (var (key, value) in source)
        {
            target[key] = target.GetValueOrDefault(key) + value;
        }
    }
}

/// <summary>
/// Die Zahlen einer Minute. <see cref="NotFound"/>: 404 von Menschen, auch über der Grenze der Pfade.
/// <see cref="Requests"/> und <see cref="Errors"/>: alle Antworten der App, auch von Bots, Admins und Dateien.
/// </summary>
internal sealed class MinuteCounts
{
    public int PageViews { get; set; }

    public int Visitors { get; set; }

    public int BotHits { get; set; }

    public int BotNotFound { get; set; }

    public int NotFound { get; set; }

    public int Requests { get; set; }

    public int Errors { get; set; }

    public MinuteCounts Add(MinuteCounts other)
    {
        PageViews += other.PageViews;
        Visitors += other.Visitors;
        BotHits += other.BotHits;
        BotNotFound += other.BotNotFound;
        NotFound += other.NotFound;
        Requests += other.Requests;
        Errors += other.Errors;
        return this;
    }
}

/// <summary>Die Zahlen einer Stunde. Ein Besucher zählt in der Stunde seines ersten Aufrufs am Tag.</summary>
internal sealed class HourCounts
{
    public int Visitors { get; set; }

    public int PageViews { get; set; }

    public Dictionary<string, int> Sources { get; } = [];

    public HourCounts Add(HourCounts other)
    {
        Visitors += other.Visitors;
        PageViews += other.PageViews;
        DayCounts.Merge(Sources, other.Sources);
        return this;
    }
}
