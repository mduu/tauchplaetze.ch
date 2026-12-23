using Tauchplaetze.Core.CrossCutting.Hosting;
using Tauchplaetze.Core.Features.DiveSites;

namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>Ordnet einen Pfad einer Art von öffentlicher Seite zu. Grundlage sind die Segmente aus <see cref="PublicPaths"/>.</summary>
internal static class PageClassifier
{
    private static readonly string[] IgnoredPrefixes = ["/_framework", "/_content", "/_blazor", "/admin", "/platform", "/api", "/3d", "/media", "/social", "/health", "/alive", "/ready", "/error", "/not-found"];

    private static readonly HashSet<string> ProbeExtensions = new(
        [".php", ".asp", ".aspx", ".jsp", ".cgi", ".env", ".sql", ".bak", ".old", ".zip", ".gz", ".tar", ".rar", ".xml", ".ini", ".log", ".yml", ".yaml", ".config"],
        StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> ProbeSegments = new(["cgi-bin", "phpmyadmin", "vendor", "wordpress", "wp"], StringComparer.OrdinalIgnoreCase);

    private static readonly (PageKind Kind, IReadOnlyDictionary<string, string> Segments)[] Sections =
    [
        (PageKind.Forecast, PublicPaths.Forecast),
        (PageKind.About, PublicPaths.About),
        (PageKind.Echolot, PublicPaths.Echolot),
        (PageKind.Partner, PublicPaths.Partner),
        (PageKind.Shipping, PublicPaths.Shipping),
    ];

    /// <summary>Endpunkte, Admin, Konto und Dateien des Frameworks zählen nie, auch nicht als «nicht gefunden».</summary>
    public static bool IsIgnored(string path) =>
        IgnoredPrefixes.Any(prefix => path.Equals(prefix, StringComparison.OrdinalIgnoreCase) || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
        || Segments(path) is [var language, "account", ..] && PublicPaths.Languages.Contains(language);

    /// <summary>
    /// Typische Adressen von Scannern: Dateien von PHP, ASP oder Backups, versteckte Ordner wie <c>/.env</c> oder <c>/.git</c>, WordPress.
    /// Ein 404 darauf zählt wie ein Bot, auch mit dem User-Agent eines Browsers.
    /// </summary>
    public static bool IsProbe(string path) =>
        Segments(path).Any(segment => segment.StartsWith('.') || segment.StartsWith("wp-", StringComparison.OrdinalIgnoreCase)
            || ProbeSegments.Contains(segment) || ProbeExtensions.Contains(Path.GetExtension(segment)));

    /// <summary>Die Seite mit Sprache und Key (Slug bei Platz, Gewässer und Füllstation, sonst leer). <c>null</c>: keine öffentliche Seite mit Sprache.</summary>
    public static PageHit? Classify(string path)
    {
        if (IsIgnored(path) || Segments(path) is not [var language, .. var rest] || !PublicPaths.Languages.Contains(language))
        {
            return null;
        }

        return rest switch
        {
            [] => new PageHit(PageKind.Start, "", language),
            [var section] when section == PublicPaths.DiveSites[language] => new PageHit(PageKind.Directory, "", language),
            [var section, var slug] when section == PublicPaths.DiveSites[language] && !ReservedSlugs.All.Contains(slug) => new PageHit(PageKind.DiveSite, Key(slug), language),
            [var section] when section == PublicPaths.WaterBodies[language] => new PageHit(PageKind.WaterBodies, "", language),
            [var section, var slug] when section == PublicPaths.WaterBodies[language] => new PageHit(PageKind.WaterBody, Key(slug), language),
            [var section] when section == PublicPaths.FillingStations[language] => new PageHit(PageKind.FillingStations, "", language),
            [var section, var slug] when section == PublicPaths.FillingStations[language] => new PageHit(PageKind.FillingStation, Key(slug), language),
            [var section] when Sections.FirstOrDefault(s => s.Segments[language] == section) is { Segments: not null } match => new PageHit(match.Kind, "", language),
            _ => new PageHit(PageKind.Other, "", language),
        };
    }

    private static string[] Segments(string path) => path.Split('/', StringSplitOptions.RemoveEmptyEntries);

    private static string Key(string slug) => AnalyticsRules.Truncate(slug.ToLowerInvariant(), AnalyticsRules.KeyLength);
}

internal readonly record struct PageHit(PageKind Kind, string Key, string Language);
