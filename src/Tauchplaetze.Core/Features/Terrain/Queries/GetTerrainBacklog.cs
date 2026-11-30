using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Terrain.Queries;

/// <summary>Zahl der Plätze, die ein Raster brauchen. Der Worker ruft <see cref="Commands.GenerateTerrainsCommand"/> nur, wenn sie grösser als 0 ist.</summary>
public record GetTerrainBacklogQuery;

internal class GetTerrainBacklogHandler(TerrainBacklog backlog) : IQueryHandler<GetTerrainBacklogQuery, int>
{
    public async Task<int> Handle(GetTerrainBacklogQuery query, CancellationToken ct = default) => (await backlog.Sites(ct)).Count;
}
