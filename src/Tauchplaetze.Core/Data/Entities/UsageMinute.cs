namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Summen einer Minute für die Live-Ansicht (Story 012). Der Flush löscht sie nach <c>AnalyticsRules.MinuteRetention</c>.</summary>
internal class UsageMinute
{
    /// <summary>Beginn der Minute in UTC.</summary>
    public DateTime Minute { get; set; }

    public int PageViews { get; set; }

    public int Visitors { get; set; }

    public int BotHits { get; set; }

    public int BotNotFound { get; set; }

    /// <summary>Anfragen von Menschen mit 404.</summary>
    public int NotFound { get; set; }

    /// <summary>Alle Antworten der App.</summary>
    public int Requests { get; set; }

    /// <summary>Antworten mit Status ab 500.</summary>
    public int Errors { get; set; }
}
