using Tauchplaetze.Core.CrossCutting.Hosting;

namespace Tauchplaetze.Web.CrossCutting.Localization;

/// <summary>Übersetzte Pfadsegmente der öffentlichen Seiten (`i18n.md`, «URLs und Kultur»).</summary>
internal static class PublicRoutes
{
    public const string Instagram = "https://www.instagram.com/tauchplaetze.ch/";

    public static readonly IReadOnlyDictionary<string, string> DiveSites = PublicPaths.DiveSites;

    public static readonly IReadOnlyDictionary<string, string> WaterBodies = PublicPaths.WaterBodies;

    public static readonly IReadOnlyDictionary<string, string> Forecast = new Dictionary<string, string>
    {
        ["de"] = "prognose",
        ["en"] = "forecast",
        ["fr"] = "prevision",
        ["it"] = "previsione",
    };

    public static readonly IReadOnlyDictionary<string, string> Versions = new Dictionary<string, string>
    {
        ["de"] = "versionen",
        ["en"] = "versions",
        ["fr"] = "versions",
        ["it"] = "versioni",
    };

    public static readonly IReadOnlyDictionary<string, string> About = new Dictionary<string, string>
    {
        ["de"] = "ueber",
        ["en"] = "about",
        ["fr"] = "a-propos",
        ["it"] = "chi-siamo",
    };

    public static readonly IReadOnlyDictionary<string, string> Echolot = new Dictionary<string, string>
    {
        ["de"] = "echolot",
        ["en"] = "sonar",
        ["fr"] = "sondeur",
        ["it"] = "ecoscandaglio",
    };

    public static readonly IReadOnlyDictionary<string, string> Partner = new Dictionary<string, string>
    {
        ["de"] = "partner",
        ["en"] = "partners",
        ["fr"] = "partenaires",
        ["it"] = "partner",
    };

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

    /// <summary>Seite «Tauchen und Schifffahrt» (Story 005).</summary>
    public static readonly IReadOnlyDictionary<string, string> Shipping = new Dictionary<string, string>
    {
        ["de"] = "schifffahrt",
        ["en"] = "shipping",
        ["fr"] = "navigation",
        ["it"] = "navigazione",
    };

    private static readonly IReadOnlyList<IReadOnlyDictionary<string, string>> Sections = [DiveSites, WaterBodies, Forecast, Versions, About, Echolot, Partner, Edit, New, Report, Shipping];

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

    public static string DiveSite(string language, string slug) => $"/{language}/{DiveSites[language]}/{slug}";

    public static string WaterBody(string language, string slug) => $"/{language}/{WaterBodies[language]}/{slug}";

    /// <summary>Formular «Tauchgang melden» eines Platzes (`dive-site.md`, «Meldungen»).</summary>
    public static string DiveSiteReport(string language, string slug) => $"{DiveSite(language, slug)}/{Report[language]}";

    public static string DiveSiteVersions(string language, string slug) => $"{DiveSite(language, slug)}/{Versions[language]}";

    /// <summary>Der Bearbeiten-Modus eines Platzes (`ux.md`, «Bearbeiten»). Nur angemeldet, `noindex`.</summary>
    public static string DiveSiteEdit(string language, string slug) => $"{DiveSite(language, slug)}/{Edit[language]}";

    /// <summary>Der Pfad ist der Bearbeiten-Modus eines Platzes: `/{sprache}/{plätze}/{slug}/{bearbeiten}`.</summary>
    public static bool IsDiveSiteEdit(string? path)
    {
        var segments = (path ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments is [var language, var section, _, var edit]
            && DiveSites.TryGetValue(language, out var sites) && sites == section
            && Edit[language] == edit;
    }

    /// <summary>Die Seite «Neuen Platz vorschlagen» (`ux.md`, «Neuer Platz»). Nur angemeldet, `noindex`.</summary>
    public static string NewDiveSite(string language) => $"/{language}/{DiveSites[language]}/{New[language]}";

    /// <summary>Der Pfad ist eine interaktive Seite der Website: der Bearbeiten-Modus oder «Neuen Platz vorschlagen».</summary>
    public static bool IsInteractive(string? path)
    {
        var segments = (path ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);
        return IsDiveSiteEdit(path)
            || (segments is [var language, var section, var name]
                && DiveSites.TryGetValue(language, out var sites) && sites == section && New[language] == name);
    }

    /// <summary>Das Segment <paramref name="segment"/> einer Sprache in einer anderen Sprache. Unbekannte Segmente bleiben gleich.</summary>
    public static string TranslateSection(string segment, string language) =>
        Sections.FirstOrDefault(s => s.Values.Contains(segment)) is { } section ? section[language] : segment;
}
