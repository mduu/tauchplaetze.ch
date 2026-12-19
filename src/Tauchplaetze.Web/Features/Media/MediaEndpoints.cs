using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.Media.Queries;
using Tauchplaetze.Core.Features.Social;
using Tauchplaetze.Core.Features.Social.Queries;
using Tauchplaetze.Web.CrossCutting.RateLimiting;
using Tauchplaetze.Web.Features.Accounts;

namespace Tauchplaetze.Web.Features.Media;

/// <summary>
/// Vorschau privater Fotos im CMS, dazu die öffentlichen Bildgrössen (`/media/{id}/{datei}`) und die Bilder für Instagram (`/social/{datei}`).
/// Die Container sind privat. Die App liefert aus, damit die Grenzen von <see cref="PublicFiles"/> greifen.
/// </summary>
internal static class MediaEndpoints
{
    /// <summary>Pfad der Vorschau privater Fotos im CMS, mit `{id}` und `{file}`.</summary>
    public const string PendingPathTemplate = "/admin/medien/{id}/{file}";

    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/admin/medien/{id:guid}/{file}", async (Guid id, string file, HttpContext context, IQueryHandler<GetPendingMediaFileQuery, MediaFile?> files) =>
        {
            var media = await files.Handle(new GetPendingMediaFileQuery(AccountCookie.UserId(context.User)!, id, file), context.RequestAborted);
            context.Response.Headers.CacheControl = "private, no-store";
            return media is null ? Results.NotFound() : Results.File(media.Content, media.ContentType);
        }).RequireAuthorization();

        endpoints.MapGet($"{MediaFiles.PublicPath}/{{id:guid}}/{{file}}", Photo).RequireRateLimiting(PublicFiles.RateLimitPolicy);
        endpoints.MapGet($"{SocialImageFiles.PublicPath}/{{file}}", SocialImage).RequireRateLimiting(PublicFiles.SocialRateLimitPolicy);
        return endpoints;
    }

    private static Task<IResult> Photo(Guid id, string file, HttpContext context, IQueryHandler<GetPublicMediaFileQuery, MediaFile?> files)
    {
        return PublicFiles.Deliver(context, Load, PublicFiles.Immutable);

        async Task<(byte[] Content, string ContentType)?> Load() =>
            await files.Handle(new GetPublicMediaFileQuery(id, file), context.RequestAborted) is { } media ? (media.Content, media.ContentType) : null;
    }

    /// <remarks>Ohne Tagesbudget, `noindex` statt Sperre in `robots.txt`: `infrastructure.md`, «Fotos und 3D».</remarks>
    private static Task<IResult> SocialImage(string file, HttpContext context, IQueryHandler<GetSocialImageQuery, byte[]?> images)
    {
        context.Response.Headers["X-Robots-Tag"] = "noindex";
        return PublicFiles.Deliver(context, Load, "public, max-age=86400", daily: false);

        async Task<(byte[] Content, string ContentType)?> Load() =>
            await images.Handle(new GetSocialImageQuery(file), context.RequestAborted) is { } image ? (image, "image/jpeg") : null;
    }
}
