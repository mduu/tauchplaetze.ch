using System.Linq.Expressions;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>Was die Seite eines Platzes aus seinem Eintrag in `SiteTerrains` zeigt (`data-sources.md`, «Übergang»).</summary>
internal static class TerrainView
{
    /// <summary>
    /// Der Eintrag ersetzt den Rückfall auf die statischen Dateien: mit Datei oder mit einem Ergebnis ohne Raster.
    /// Ein Fehler oder ein Wunsch der Moderation ohne Datei zählt wie «noch nie gerechnet».
    /// </summary>
    public static readonly Expression<Func<SiteTerrain, bool>> ReplacesFallback =
        t => t.File != null || (t.Status != TerrainStatus.Failed && t.Status != TerrainStatus.Requested);

    private static readonly Func<SiteTerrain, bool> Replaces = ReplacesFallback.Compile();

    /// <summary>Die Datei oder der Ersatz des Rückfalls, so wie die Seite ihn zeigt. <c>null</c>: Rückfall.</summary>
    public static (string? File, bool Replaced) Of(SiteTerrain? terrain) =>
        terrain is not null && Replaces(terrain) ? (terrain.File, true) : (null, false);
}
