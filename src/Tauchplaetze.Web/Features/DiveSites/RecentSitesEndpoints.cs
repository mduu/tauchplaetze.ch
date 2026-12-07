using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.DiveSites.Queries;
using Tauchplaetze.Web.CrossCutting.Localization;

namespace Tauchplaetze.Web.Features.DiveSites;

/// <summary>
/// Zeichnet die Kacheln «Zuletzt angesehen» mit den Werten von heute (`ux.md`, «Platzseite»).
/// POST, damit die Liste nicht in Adressen und Protokollen landet. Kein Cache: Die Liste ist pro Browser.
/// </summary>
internal static class RecentSitesEndpoints
{
    public static string Path(string language) => $"/{language}/recent-sites";

    public static IEndpointRouteBuilder MapRecentSitesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/{lang}/recent-sites", async Task<Results<RazorComponentResult<RecentSiteCards>, NotFound>> (string lang, [FromBody] string[] slugs, HttpContext context, IQueryHandler<GetRecentSitesQuery, IReadOnlyList<RecentSite>> recent) =>
        {
            if (!Languages.All.Contains(lang))
            {
                return TypedResults.NotFound();
            }

            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Languages.CultureOf(lang);
            var sites = await recent.Handle(new GetRecentSitesQuery(lang, slugs), context.RequestAborted);
            context.Response.Headers.CacheControl = "no-store";
            return new RazorComponentResult<RecentSiteCards>(new { Sites = sites, Language = lang });
        }).DisableAntiforgery();

        return endpoints;
    }
}
