using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.CrossCutting.Hosting;

namespace Tauchplaetze.Core.Features.Terrain.Queries;

/// <summary>Eine Datei eines Höhenrasters für die 3D-Ansicht. <c>null</c>, wenn es sie nicht gibt oder ein Bot fragt (`infrastructure.md`, «Fotos und 3D»).</summary>
public record GetTerrainFileQuery(string File, string? UserAgent);

internal class GetTerrainFileHandler(ITerrainStore store) : IQueryHandler<GetTerrainFileQuery, byte[]?>
{
    public async Task<byte[]?> Handle(GetTerrainFileQuery query, CancellationToken ct = default) =>
        TerrainFiles.IsValidName(query.File) && !IsBot(query.UserAgent) ? await store.Load(query.File, ct) : null;

    private static bool IsBot(string? userAgent) => BotDetector.Detect(userAgent) is not (null or BotDetector.Screenshots);
}
