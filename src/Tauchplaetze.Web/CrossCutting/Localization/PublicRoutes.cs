using Tauchplaetze.Core.CrossCutting.Hosting;

namespace Tauchplaetze.Web.CrossCutting.Localization;

/// <summary>Übersetzte Pfadsegmente der öffentlichen Seiten (`i18n.md`, «URLs und Kultur»).</summary>
internal static class PublicRoutes
{
    public const string Instagram = "https://www.instagram.com/tauchplaetze.ch/";

    public static readonly IReadOnlyDictionary<string, string> DiveSites = PublicPaths.DiveSites;

    public static readonly IReadOnlyDictionary<string, string> WaterBodies = PublicPaths.WaterBodies;

    public static readonly IReadOnlyDictionary<string, string> Forecast = PublicPaths.Forecast;

    public static readonly IReadOnlyDictionary<string, string> FillingStations = PublicPaths.FillingStations;

    public static readonly IReadOnlyDictionary<string, string> Versions = new Dictionary<string, string>
    {
        ["de"] = "versionen",
        ["en"] = "versions",
        ["fr"] = "versions",
        ["it"] = "versioni",
    };

    public static readonly IReadOnlyDictionary<string, string> About = PublicPaths.About;

    public static readonly IReadOnlyDictionary<string, string> Echolot = PublicPaths.Echolot;

    public static readonly IReadOnlyDictionary<string, string> Partner = PublicPaths.Partner;

    public static readonly IReadOnlyDictionary<string, string> Edit = new Dictionary<string, string>
    {
        ["de"] = "bearbeiten",
        ["en"] = "edit",
        ["fr"] = "modifier",
        ["it"] = "modifica",
    };

    public static readonly IReadOnlyDictionary<string, string> New = new Dictionary<string, string>
    {
        ["de"] = "neu",
        ["en"] = "new",
        ["fr"] = "nouveau",
        ["it"] = "nuovo",
    };

    public static readonly IReadOnlyDictionary<string, string> Report = new Dictionary<string, string>
    {
        ["de"] = "melden",
        ["en"] = "report",
        ["fr"] = "signaler",
        ["it"] = "segnala",
    };

    public static readonly IReadOnlyDictionary<string, string> Shipping = PublicPaths.Shipping;

    private static readonly IReadOnlyList<IReadOnlyDictionary<string, string>> Sections = [DiveSites, WaterBodies, FillingStations, Forecast, Versions, About, Echolot, Partner, Edit, New, Report, Shipping];

    /// <summary>Die Seite «Über», optional mit Anker (`prognose`, `quellen`, `impressum`, `datenschutz`).</summary>
    public static string AboutPage(string language, string? anchor = null) => $"/{language}/{About[language]}{(anchor is null ? "" : "#" + anchor)}";

    /// <summary>Die Seite «Echolot»: Datenstand und Neuigkeiten (`ux.md`, «Echolot»).</summary>
    public static string EcholotPage(string language) => $"/{language}/{Echolot[language]}";

    /// <summary>Die Seite «Partner» (`ux.md`, «Partner»).</summary>
    public static string PartnerPage(string language) => $"/{language}/{Partner[language]}";

    /// <summary>Die Seite «Tauchen und Schifffahrt» (Story 005).</summary>
    public static string ShippingPage(string language) => $"/{language}/{Shipping[language]}";

    /// <summary>Das Kontaktformular auf «Über», optional mit vorausgefülltem Bezug (z.B. Name eines Platzes).</summary>
    public static string Contact(string language, string? reference = null) =>
        $"/{language}/{About[language]}{(reference is null ? "" : "?bezug=" + Uri.EscapeDataString(reference))}#kontakt";

    public static string FillingStationsPage(string language) => $"/{language}/{FillingStations[language]}";

    public static string FillingStation(string language, string slug) => $"{FillingStationsPage(language)}/{slug}";

    public static string DiveSite(string language, string slug) => $"/{language}/{DiveSites[language]}/{slug}";

    public static string WaterBody(string language, string slug) => $"/{language}/{WaterBodies[language]}/{slug}";

    /// <summary>Formular «Tauchgang melden» eines Platzes (`dive-site.md`, «Meldungen»).</summary>
    public static string DiveSiteReport(string language, string slug) => $"{DiveSite(language, slug)}/{Report[language]}";

    public static string DiveSiteVersions(string language, string slug) => $"{DiveSite(language, slug)}/{Versions[language]}";

    /// <summary>Der Bearbeiten-Modus eines Platzes (`ux.md`, «Bearbeiten»). Nur angemeldet, `noindex`.</summary>
    public static string DiveSiteEdit(string language, string slug) => $"{DiveSite(language, slug)}/{Edit[language]}";

    /// <summary>Der Bearbeiten-Modus einer Füllstation (Story 016). Nur angemeldet, `noindex`.</summary>
    public static string FillingStationEdit(string language, string slug) => $"{FillingStation(language, slug)}/{Edit[language]}";

    public static string FillingStationVersions(string language, string slug) => $"{FillingStation(language, slug)}/{Versions[language]}";

    public static string NewFillingStation(string language) => $"{FillingStationsPage(language)}/{New[language]}";

    /// <summary>Die Seite «Neuen Platz vorschlagen» (`ux.md`, «Neuer Platz»). Nur angemeldet, `noindex`.</summary>
    public static string NewDiveSite(string language) => $"/{language}/{DiveSites[language]}/{New[language]}";

    /// <summary>Der Pfad ist eine interaktive Seite der Website: der Bearbeiten-Modus oder das Vorschlagen eines Platzes oder einer Füllstation.</summary>
    public static bool IsInteractive(string? path)
    {
        var segments = (path ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments is [var language, var section, ..]
            && Edit.ContainsKey(language)
            && (DiveSites[language] == section || FillingStations[language] == section)
            && (segments is [_, _, _, var edit] ? edit == Edit[language] : segments is [_, _, var name] && name == New[language]);
    }

    /// <summary>Das Segment <paramref name="segment"/> einer Sprache in einer anderen Sprache. Unbekannte Segmente bleiben gleich.</summary>
    public static string TranslateSection(string segment, string language) =>
        Sections.FirstOrDefault(s => s.Values.Contains(segment)) is { } section ? section[language] : segment;
}
