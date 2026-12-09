using System.Globalization;
using Tauchplaetze.Web.Features.Accounts;

namespace Tauchplaetze.Web.Features.Platform;

/// <summary>
/// Alte Adressen leiten auf ihren neuen Ort (`cms.md`, «Bereiche»). Mails und Lesezeichen zeigen noch dorthin.
/// Die Übersicht der Plattform ist Teil der Übersicht unter `/admin`.
/// «Meine Vorschläge» mit 302: Das Ziel hängt von der Sprache im Profil ab.
/// </summary>
internal static class MovedPages
{
    private const string Platform = "/admin/plattform";

    private static readonly string[] PlatformPages = ["konten", "prognose", "jobs", "queues", "inhalt"];

    public static IEndpointRouteBuilder MapMovedPages(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/admin/prognose", () => Results.Redirect($"{Platform}/prognose", permanent: true));
        endpoints.MapGet("/admin/meine-vorschlaege", () => Results.Redirect(AccountPaths.Proposals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)));
        endpoints.MapGet("/platform", () => Results.Redirect("/admin", permanent: true));
        endpoints.MapGet(Platform, () => Results.Redirect("/admin", permanent: true));
        foreach (var page in PlatformPages)
        {
            endpoints.MapGet($"/platform/{page}", () => Results.Redirect($"{Platform}/{page}", permanent: true));
        }

        endpoints.MapGet("/platform/konten/{id}", (string id) => Results.Redirect($"{Platform}/konten/{Uri.EscapeDataString(id)}", permanent: true));
        return endpoints;
    }
}
