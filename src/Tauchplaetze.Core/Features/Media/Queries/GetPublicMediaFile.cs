using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Media.Queries;

/// <summary>
/// Eine Bildgrösse eines freigegebenen Fotos für die Auslieferung unter <see cref="MediaFiles.PublicPath"/> (`infrastructure.md`, «Fotos»).
/// <c>null</c>, wenn es die Datei im Container `media` nicht gibt oder der Name keine Bildgrösse ist.
/// </summary>
public record GetPublicMediaFileQuery(Guid MediaId, string File);

internal class GetPublicMediaFileHandler(IMediaStore store) : IQueryHandler<GetPublicMediaFileQuery, MediaFile?>
{
    public async Task<MediaFile?> Handle(GetPublicMediaFileQuery query, CancellationToken ct = default) =>
        MediaFiles.IsRendition(query.File) && await store.LoadPublic(query.MediaId, query.File, ct) is { } content
            ? new MediaFile(content, MediaFiles.ContentTypeOf(query.File))
            : null;
}
