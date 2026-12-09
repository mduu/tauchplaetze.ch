namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>Die Auswertung eines Zeitraums bis heute (`cms.md`, «Analyse»). Jede Liste ist absteigend sortiert, die Verläufe haben einen Wert pro Tag.</summary>
public record UsageReport(
    IReadOnlyList<DateOnly> Days,
    UsageTotals Totals,
    IReadOnlyList<int> VisitorsPerDay,
    IReadOnlyList<int> PageViewsPerDay,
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
