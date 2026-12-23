namespace Tauchplaetze.Core.CrossCutting.Hosting;

/// <summary>Pfadsegmente der öffentlichen Seiten in den vier Sprachen (`i18n.md`, «URLs und Kultur»). Die Web-App nutzt dieselben Segmente.</summary>
public static class PublicPaths
{
    public static readonly IReadOnlyList<string> Languages = ["de", "en", "fr", "it"];

    public static readonly IReadOnlyDictionary<string, string> DiveSites = new Dictionary<string, string>
    {
        ["de"] = "tauchplaetze",
        ["en"] = "dive-sites",
        ["fr"] = "sites-de-plongee",
        ["it"] = "siti-di-immersione",
    };

    public static readonly IReadOnlyDictionary<string, string> WaterBodies = new Dictionary<string, string>
    {
        ["de"] = "gewaesser",
        ["en"] = "waters",
        ["fr"] = "eaux",
        ["it"] = "acque",
    };

    public static readonly IReadOnlyDictionary<string, string> FillingStations = new Dictionary<string, string>
    {
        ["de"] = "fuellstationen",
        ["en"] = "filling-stations",
        ["fr"] = "stations-de-gonflage",
        ["it"] = "stazioni-di-ricarica",
    };

    public static readonly IReadOnlyDictionary<string, string> Forecast = new Dictionary<string, string>
    {
        ["de"] = "prognose",
        ["en"] = "forecast",
        ["fr"] = "prevision",
        ["it"] = "previsione",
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

    /// <summary>Seite «Tauchen und Schifffahrt» (Story 005).</summary>
    public static readonly IReadOnlyDictionary<string, string> Shipping = new Dictionary<string, string>
    {
        ["de"] = "schifffahrt",
        ["en"] = "shipping",
        ["fr"] = "navigation",
        ["it"] = "navigazione",
    };

    public static string DiveSite(string language, string slug) => $"/{language}/{DiveSites[language]}/{slug}";

    public static string WaterBody(string language, string slug) => $"/{language}/{WaterBodies[language]}/{slug}";

    public static string FillingStation(string language, string slug) => $"/{language}/{FillingStations[language]}/{slug}";
}
