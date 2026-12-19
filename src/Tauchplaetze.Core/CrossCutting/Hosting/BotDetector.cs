namespace Tauchplaetze.Core.CrossCutting.Hosting;

/// <summary>Erkennt Bots am User-Agent, für die Analyse (Story 011, «Bots») und die Höhenraster (`infrastructure.md`, «Fotos und 3D»). Bekannte Bots tragen ihren Namen, alle übrigen heissen <see cref="Other"/>.</summary>
internal static class BotDetector
{
    public const string Other = "other";

    /// <summary>Die Screenshots neuer Funktionen aus der CI (Story 010). Sie zählen als Bot, bekommen aber das Höhenraster der 3D-Ansicht.</summary>
    public const string Screenshots = "tauchplaetze-screenshots";

    private static readonly string[] Known =
    [
        Screenshots,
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
