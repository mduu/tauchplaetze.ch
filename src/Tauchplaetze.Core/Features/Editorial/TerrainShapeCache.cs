using System.Collections.Concurrent;
using Tauchplaetze.Core.Features.Terrain;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Die Form pro Raster für die Erstbewertung. Der Name einer Datei enthält den Hash ihres Inhalts, ein Eintrag veraltet darum nie.</summary>
internal class TerrainShapeCache
{
    private readonly ConcurrentDictionary<string, TerrainShape?> shapes = new();

    public bool TryGet(string file, out TerrainShape? shape) => shapes.TryGetValue(file, out shape);

    public void Set(string file, TerrainShape? shape) => shapes[file] = shape;
}
