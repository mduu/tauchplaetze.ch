using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Terrain.Queries;

/// <summary>Eine Datei eines Höhenrasters für die 3D-Ansicht. <c>null</c>, wenn es sie nicht gibt.</summary>
public record GetTerrainFileQuery(string File);

internal class GetTerrainFileHandler(ITerrainStore store) : IQueryHandler<GetTerrainFileQuery, byte[]?>
{
    public async Task<byte[]?> Handle(GetTerrainFileQuery query, CancellationToken ct = default) =>
        TerrainFiles.IsValidName(query.File) ? await store.Load(query.File, ct) : null;
}
