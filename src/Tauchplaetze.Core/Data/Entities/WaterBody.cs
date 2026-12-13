using NetTopologySuite.Geometries;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Data.Entities;

internal class WaterBody
{
    public int Id { get; set; }

    public required string Slug { get; set; }

    public required string NameDe { get; set; }

    public string? NameEn { get; set; }

    public string? NameFr { get; set; }

    public string? NameIt { get; set; }

    public WaterBodyType WaterBodyType { get; set; }

    public Geometry? Outline { get; set; }

    public required Point Centroid { get; set; }

    public string? SwissTlmId { get; set; }

    public string? AlplakesLakeKey { get; set; }

    public string? AlplakesModel3d { get; set; }

    public string? AlplakesSimstratKey { get; set; }

    public Point? SatellitePoint { get; set; }

    /// <summary>Höhe des Seespiegels in m ü. M., gerundet. <c>null</c> bei Flüssen und wenn unbekannt.</summary>
    public int? Elevation { get; set; }

    public bool IsActive { get; set; }

    /// <summary><see cref="WaterBodyFacts"/> als JSON, aus dem Seed. <c>null</c>: keine Angaben.</summary>
    public string? Facts { get; set; }

    /// <summary>Grund, gepflegt von der Moderation (Story 014).</summary>
    public WaterBodyBottom Bottom { get; set; }

    /// <summary>Wofür das Gewässer bei Tauchern bekannt ist, ein bis drei Sätze pro Sprache. Fehlt eine Sprache, gilt Deutsch.</summary>
    public string? KnownForDe { get; set; }

    public string? KnownForEn { get; set; }

    public string? KnownForFr { get; set; }

    public string? KnownForIt { get; set; }

    public List<WaterBodyHydroStation> HydroStations { get; set; } = [];
}
