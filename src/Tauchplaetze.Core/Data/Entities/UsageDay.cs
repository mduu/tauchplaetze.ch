namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Summen eines Tages (`datastructure.md`, «Analyse»). Nur Zähler, keine Rohdaten.</summary>
internal class UsageDay
{
    public DateOnly Date { get; set; }

    public int Visitors { get; set; }

    public int PageViews { get; set; }

    /// <summary>Anfragen von Bots auf Seiten mit Status 200.</summary>
    public int BotHits { get; set; }

    /// <summary>Anfragen von Bots mit 404, ohne Pfad (Entscheid Marc, 09.12.2026).</summary>
    public int BotNotFound { get; set; }
}
