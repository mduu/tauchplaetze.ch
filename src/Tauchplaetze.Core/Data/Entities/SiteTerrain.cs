using Tauchplaetze.Core.Features.Terrain;

namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Das Höhenraster der 3D-Ansicht eines Platzes und der Stand seiner Berechnung (Story 007). Fehlt die Zeile, rechnet der Job das Raster.</summary>
internal class SiteTerrain
{
    public Guid DiveSiteId { get; set; }

    public TerrainStatus Status { get; set; }

    /// <summary>Die Koordinate des Platzes bei der Berechnung. Weicht sie um mehr als <see cref="TerrainRules.MovedMetres"/> ab, rechnet der Job neu.</summary>
    public double Latitude { get; set; }

    public double Longitude { get; set; }

    /// <summary>Ecke im Südwesten in LV95.</summary>
    public int East { get; set; }

    public int North { get; set; }

    /// <summary>See von swissBATHY3D, <c>null</c> ohne.</summary>
    public string? Lake { get; set; }

    /// <summary>Name der Datei im Blob Storage, nur bei <see cref="TerrainStatus.Ready"/>.</summary>
    public string? File { get; set; }

    public DateTimeOffset CheckedAt { get; set; }

    /// <summary>Die Version der Regeln bei der Berechnung. Ist sie älter als <see cref="TerrainRules.Version"/>, rechnet der Job neu.</summary>
    public int Version { get; set; }
}
