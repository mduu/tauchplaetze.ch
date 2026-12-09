namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>
/// Die Auswertung eines Zeitraums bis heute (`cms.md`, «Analyse»). Jede Liste ist absteigend sortiert, die Verläufe haben einen Wert pro Tag.
/// <see cref="BotsPerDay"/>: alle Anfragen von Bots, auch mit 404.
/// </summary>
public record UsageReport(
    IReadOnlyList<DateOnly> Days,
    UsageTotals Totals,
    IReadOnlyList<int> VisitorsPerDay,
    IReadOnlyList<int> PageViewsPerDay,
    IReadOnlyList<int> BotsPerDay,
    IReadOnlyList<UsageCount> Sources,
    IReadOnlyList<UsageCount> Devices,
    IReadOnlyList<UsageSite> TopSites,
    IReadOnlyList<UsageCount> Pages,
    IReadOnlyList<UsageCount> Languages,
    IReadOnlyList<UsageCount> Bots,
    IReadOnlyList<UsageCount> NotFound)
{
    public bool HasData => Totals.PageViews > 0 || Totals.BotHits > 0 || Totals.BotNotFound > 0 || NotFound.Count > 0;
}

/// <summary>
/// Summen des Zeitraums. <see cref="Visitors"/> addiert die Besucher der einzelnen Tage. Die Anteile sind <c>null</c> ohne Daten.
/// <see cref="BotNotFound"/>: Anfragen von Bots auf unbekannte Adressen.
/// </summary>
public record UsageTotals(int Visitors, int PageViews, int BotHits, int BotNotFound, double? MobileShare, double? BotShare);

/// <summary>Ein Zähler mit Namen: Herkunft, Gerät, Art der Seite, Sprache, Bot oder Pfad.</summary>
public record UsageCount(string Name, int Count);

/// <summary>Ein meistbesuchter Platz mit seinen Aufrufen pro Tag.</summary>
public record UsageSite(string Slug, string Name, int Views, IReadOnlyList<int> ViewsPerDay);

/// <summary>
/// Die Live-Ansicht (Story 012): die letzten 60 Minuten und die letzten 24 Stunden, Zeiten in Schweizer Zeit.
/// <see cref="PerHour"/> nimmt Besucher und Aufrufe aus den Stunden, die übrigen Zahlen aus den Minuten.
/// </summary>
public record LiveUsage(
    IReadOnlyList<DateTime> Minutes,
    IReadOnlyList<LiveCounts> PerMinute,
    LiveCounts LastFiveMinutes,
    IReadOnlyList<DateTime> Hours,
    IReadOnlyList<LiveCounts> PerHour,
    IReadOnlyList<UsageSeries> SourcesPerHour,
    IReadOnlyList<AppStartMarker> Starts);

/// <summary>Zahlen einer Minute, einer Stunde oder einer Summe. <see cref="ErrorRate"/> ist <c>null</c> ohne Anfragen.</summary>
public record LiveCounts(int PageViews, int Visitors, int BotHits, int BotNotFound, int NotFound, int Requests, int Errors)
{
    public static readonly LiveCounts None = new(0, 0, 0, 0, 0, 0, 0);

    public double? ErrorRate => Requests > 0 ? (double)Errors / Requests : null;

    public LiveCounts Add(LiveCounts other) => new(
        PageViews + other.PageViews, Visitors + other.Visitors, BotHits + other.BotHits, BotNotFound + other.BotNotFound,
        NotFound + other.NotFound, Requests + other.Requests, Errors + other.Errors);
}

/// <summary>Ein Zähler mit Werten pro Zeitpunkt, etwa eine Herkunft pro Stunde.</summary>
public record UsageSeries(string Name, int Total, IReadOnlyList<int> Values);

/// <summary>Ein Start der App in Schweizer Zeit. <see cref="IsDeployment"/>: ein anderer Commit als beim Start davor.</summary>
public record AppStartMarker(DateTime At, string? Commit, bool IsDeployment);
