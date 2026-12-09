namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>
/// Eine abgeschlossene GET-Anfrage nach einer HTML-Seite mit Status 200 oder 404 (Story 011, «Wie gezählt wird»).
/// <paramref name="Client"/> und <paramref name="UserAgent"/> bilden nur den Tages-Hash im Arbeitsspeicher. Sie werden nie gespeichert.
/// Anfragen eingeloggter Admins (<paramref name="IsAdmin"/>) zählen nie.
/// </summary>
public record PageRequest(
    string Path,
    int StatusCode,
    string? UserAgent,
    string? Referer,
    string? UtmSource,
    string Host,
    string Client,
    bool AcceptsHtml,
    bool IsAdmin = false);
