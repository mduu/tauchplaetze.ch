namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>Erkennt Bots am User-Agent (Story 011, «Bots»). Bekannte Bots tragen ihren Namen, alle übrigen heissen <see cref="Other"/>.</summary>
internal static class BotDetector
{
    public const string Other = "other";

    /// <remarks>Die Reihenfolge zählt: Der erste Treffer gewinnt (etwa «ChatGPT-User» vor «GPTBot»).</remarks>
    private static readonly string[] Known =
    [
        "Googlebot", "Google-InspectionTool", "Storebot-Google", "GoogleOther", "Bingbot", "DuckDuckBot", "YandexBot", "Baiduspider", "Applebot",
        "ChatGPT-User", "OAI-SearchBot", "GPTBot", "Claude-User", "Claude-SearchBot", "ClaudeBot", "PerplexityBot", "Perplexity-User", "CCBot",
        "facebookexternalhit", "meta-externalagent", "Bytespider", "AhrefsBot", "SemrushBot", "MJ12bot", "DotBot", "PetalBot", "Amazonbot",
        "SeznamBot", "Qwantbot", "Twitterbot", "LinkedInBot", "Slackbot", "Discordbot", "TelegramBot", "WhatsApp",
        "UptimeRobot", "Pingdom", "StatusCake", "Better Uptime", "Site24x7", "Uptime-Kuma", "AlwaysOn", "ReadyForRequest",
    ];

    private static readonly string[] Generic = ["bot", "crawl", "spider", "slurp", "fetch", "http-client", "httpclient", "python", "curl", "wget", "headless", "scrapy", "java/", "go-http", "okhttp", "axios", "libwww", "monitor"];

    /// <summary>Der Name des Bots. <c>null</c>: ein Mensch. Ohne User-Agent: <see cref="Other"/>.</summary>
    public static string? Detect(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return Other;
        }

        if (Array.Find(Known, name => userAgent.Contains(name, StringComparison.OrdinalIgnoreCase)) is { } known)
        {
            return known;
        }

        return Generic.Any(word => userAgent.Contains(word, StringComparison.OrdinalIgnoreCase)) ? Other : null;
    }
}
