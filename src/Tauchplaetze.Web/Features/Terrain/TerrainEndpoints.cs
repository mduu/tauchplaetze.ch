using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Terrain.Queries;

namespace Tauchplaetze.Web.Features.Terrain;

/// <summary>Liefert die Höhenraster der 3D-Ansicht aus dem Blob Storage. Der Name enthält einen Hash des Inhalts, darum darf der Browser die Datei behalten.</summary>
internal static class TerrainEndpoints
{
    /// <summary>Eigener Typ, damit die Kompression nur die Raster erfasst und nicht jede Binärdatei.</summary>
    public const string ContentType = "application/vnd.tauchplaetze.terrain";

    public static string Path(string file) => $"/3d/{file}";

    public static IEndpointRouteBuilder MapTerrainEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/3d/{file}", async (string file, HttpContext context, IQueryHandler<GetTerrainFileQuery, byte[]?> files) =>
        {
            var content = await files.Handle(new GetTerrainFileQuery(file), context.RequestAborted);
            if (content is null)
            {
                return Results.NotFound();
            }

            context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            return Results.File(content, ContentType);
        });

        return endpoints;
    }
}
