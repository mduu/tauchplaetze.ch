namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>
/// Herkunft eines Besuchs (Story 011, «Herkunft»). `utm_source` hat Vorrang vor dem Referer. Andere Websites zählen mit ihrer Domain.
/// Ein Referer der eigenen Website ist kein Einstieg und zählt als <see cref="Direct"/>.
/// </summary>
internal static class SourceClassifier
{
    public const string Direct = "direct";

    public const string OtherSearch = "search";

    public const string Other = "other";

    private static readonly string[] Brands = ["google", "bing", "duckduckgo", "ecosia", "yahoo", "instagram", "facebook"];

    private static readonly string[] SearchEngines = ["startpage", "qwant", "yandex", "baidu", "kagi", "brave", "ask", "search", "seznam", "swisscows", "mojeek"];

    private static readonly Dictionary<string, string> UtmAliases = new(StringComparer.OrdinalIgnoreCase) { ["ig"] = "instagram", ["fb"] = "facebook" };

    private static readonly HashSet<string> SecondLevelSuffixes = ["co.uk", "org.uk", "ac.uk", "com.au", "co.at", "or.at", "co.nz", "co.jp", "com.br", "co.za"];

    public static string Classify(string? referer, string? utmSource, string host)
    {
        if (Utm(utmSource) is { } utm)
        {
            return utm;
        }

        if (string.IsNullOrWhiteSpace(referer) || !Uri.TryCreate(referer, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
        {
            return Direct;
        }

        var refererHost = uri.Host.ToLowerInvariant();
        if (Domain(refererHost) == Domain(host.ToLowerInvariant().Split(':')[0]))
        {
            return Direct;
        }

        var labels = refererHost.Split('.');
        if (Array.Find(Brands, brand => labels.Contains(brand)) is { } found)
        {
            return found;
        }

        if (SearchEngines.Any(engine => labels.Contains(engine)))
        {
            return OtherSearch;
        }

        return uri.Scheme is "http" or "https" ? AnalyticsRules.Truncate(Domain(refererHost), AnalyticsRules.SourceLength) : Other;
    }

    /// <summary>Die registrierbare Domain: die letzten zwei Teile, bei Endungen wie `co.uk` drei.</summary>
    public static string Domain(string host)
    {
        var labels = host.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (labels.Length <= 2)
        {
            return string.Join('.', labels);
        }

        var take = SecondLevelSuffixes.Contains($"{labels[^2]}.{labels[^1]}") ? 3 : 2;
        return string.Join('.', labels[^take..]);
    }

    private static string? Utm(string? utmSource)
    {
        var value = new string((utmSource ?? "").Trim().ToLowerInvariant().Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_').ToArray());
        if (value.Length == 0)
        {
            return null;
        }

        value = UtmAliases.GetValueOrDefault(value, value);
        var brand = Array.Find(Brands, b => value == b || value.StartsWith(b + ".", StringComparison.Ordinal));
        return brand ?? AnalyticsRules.Truncate(value, AnalyticsRules.SourceLength);
    }
}
