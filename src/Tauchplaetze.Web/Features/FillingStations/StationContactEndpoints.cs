using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.RateLimiting;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.FillingStations.Queries;
using Tauchplaetze.Web.CrossCutting.RateLimiting;

namespace Tauchplaetze.Web.Features.FillingStations;

/// <summary>
/// E-Mail und Telefon einer Füllstation auf Klick (`ux.md`, «Füllstationen»). So stehen sie nicht im Quelltext der Seite.
/// POST, weil Crawler nur Links folgen.
/// </summary>
internal static class StationContactEndpoints
{
    public const int PerHour = 30;

    private const string RateLimitPolicy = "station-contact";

    public static string Path(string slug) => $"/api/filling-stations/{slug}/contact";

    public static void AddRateLimitPolicy(RateLimiterOptions options) =>
        options.AddPolicy(RateLimitPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter($"station-contact:{RateLimits.ClientOf(context)}", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = PerHour,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
            }));

    public static IEndpointRouteBuilder MapStationContactEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Path("{slug}"), async Task<Results<Ok<FillingStationContact>, NotFound>> (string slug, HttpContext context, IQueryHandler<GetFillingStationContactQuery, FillingStationContact?> contacts) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return await contacts.Handle(new GetFillingStationContactQuery(slug), context.RequestAborted) is { } contact
                ? TypedResults.Ok(contact)
                : TypedResults.NotFound();
        }).RequireRateLimiting(RateLimitPolicy);

        return endpoints;
    }
}
