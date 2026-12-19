using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Terrain.Queries;
using Tauchplaetze.Web.CrossCutting.RateLimiting;

namespace Tauchplaetze.Web.Features.Terrain;

/// <summary>Liefert die Höhenraster der 3D-Ansicht aus dem Blob Storage, mit den Grenzen von <see cref="PublicFiles"/>. Der Name enthält einen Hash des Inhalts, darum darf der Browser die Datei behalten.</summary>
internal static class TerrainEndpoints
{
    /// <summary>Eigener Typ, damit die Kompression nur die Raster erfasst und nicht jede Binärdatei.</summary>
    public const string ContentType = "application/vnd.tauchplaetze.terrain";

    private const string PublicPath = "/3d";

    public static string Path(string file) => $"{PublicPath}/{file}";

    public static IEndpointRouteBuilder MapTerrainEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet($"{PublicPath}/{{file}}", Terrain).RequireRateLimiting(PublicFiles.RateLimitPolicy);
        return endpoints;
    }

    private static Task<IResult> Terrain(string file, HttpContext context, IQueryHandler<GetTerrainFileQuery, byte[]?> files)
    {
        return PublicFiles.Deliver(context, Load, PublicFiles.Immutable);

        async Task<(byte[] Content, string ContentType)?> Load() =>
            await files.Handle(new GetTerrainFileQuery(file, context.Request.Headers.UserAgent.ToString()), context.RequestAborted) is { } content ? (content, ContentType) : null;
    }
}
