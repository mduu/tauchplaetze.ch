using Tauchplaetze.Web.Features.Accounts;

namespace Tauchplaetze.Web.CrossCutting.Localization;

internal static class LanguagePaths
{
    /// <summary>Link im Sprachwechsel. Bei einer angemeldeten Person führt er über das Profil, damit die Sprache beim nächsten Besuch gilt.</summary>
    public static string Link(string relativePath, string language, bool signedIn) =>
        signedIn ? AccountPaths.Language(language, Switch(relativePath, language)) : Switch(relativePath, language);

    /// <summary>Dieselbe Seite in einer anderen Sprache. Ohne Sprachpräfix führt der Link auf die Startseite der Sprache.</summary>
    /// <remarks>
    /// Das Segment nach der Sprache wird übersetzt (`/de/tauchplaetze/x` → `/fr/sites-de-plongee/x`). Der Slug bleibt.
    /// Ausnahme: «Neuer Platz» (`/de/tauchplaetze/neu`) und «Neue Füllstation» stehen an der Stelle eines Slugs und werden übersetzt. Diese Slugs sind reserviert.
    /// </remarks>
    public static string Switch(string relativePath, string language)
    {
        var path = relativePath.Split('?', '#')[0];
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0 || !Languages.IsSupported(segments[0]))
        {
            return $"/{language}";
        }

        if (PublicRoutes.IsInteractive(path) && segments.Length == 3 && PublicRoutes.New[segments[0]] == segments[2])
        {
            return segments[1] == PublicRoutes.FillingStations[segments[0]] ? PublicRoutes.NewFillingStation(language) : PublicRoutes.NewDiveSite(language);
        }

        var rest = segments[1..].Select((segment, index) => index % 2 == 0 ? PublicRoutes.TranslateSection(segment, language) : segment);

        return "/" + string.Join('/', [language, .. rest]);
    }
}
