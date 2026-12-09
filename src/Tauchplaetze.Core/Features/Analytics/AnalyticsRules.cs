namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>Grenzen gegen Wachstum im Speicher und in der Datenbank (Story 011, «Grenzen gegen Wachstum»).</summary>
internal static class AnalyticsRules
{
    public const int NotFoundPathsPerDay = 200;

    public const int PathLength = 200;

    public const int KeyLength = 120;

    public const int SourceLength = 100;

    public const int BotLength = 40;

    public const int SourcesPerDay = 300;

    public const int PagesPerDay = 5000;

    /// <summary>Danach zählt der Tag keine neuen Besucher mehr. Schützt den Speicher bei einer Flut mit wechselnden User-Agents.</summary>
    public const int VisitorsPerDay = 200_000;

    /// <summary>Danach verwirft der Flush seinen Batch. Ein kurzer Ausfall von SQL kostet so keine Zahlen, ein Batch, den SQL nie annimmt, blockiert die Analyse nicht für immer.</summary>
    public const int FlushAttempts = 15;

    /// <summary>So lange bleiben die Zahlen pro Minute in der Datenbank (Story 012).</summary>
    public static readonly TimeSpan MinuteRetention = TimeSpan.FromHours(48);

    public static string Truncate(string value, int length) => value.Length > length ? value[..length] : value;
}
