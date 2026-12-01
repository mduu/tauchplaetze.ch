namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>Regeln für das Höhenraster der 3D-Ansicht (Story 007, `data-sources.md`, «Höhenraster für die 3D-Ansicht»).</summary>
public static class TerrainRules
{
    /// <summary>
    /// Version der Regeln. Ändert sich das Raster (Auflösung, Ausschnitt, Rechnung), steigt sie, und der Job rechnet alle Plätze neu.
    /// 1: 2 m (bis 01.12.2026). 2: 1 m und Rampe am Ufer.
    /// </summary>
    public const int Version = 2;

    /// <summary>Abstand der Punkte in Metern.</summary>
    public const int Cell = 1;

    /// <summary>Halbe Kantenlänge des Ausschnitts in Metern (Block 400 × 400 m).</summary>
    public const int HalfSize = 200;

    /// <summary>Punkte pro Kante (401).</summary>
    public const int Points = HalfSize * 2 / Cell + 1;

    /// <summary>Ab dieser Verschiebung der Koordinate rechnet der Job das Raster neu.</summary>
    public const double MovedMetres = 20;

    /// <summary>Ein Raster braucht im Ausschnitt mindestens 5 m Tiefe, sonst zeigt die Ansicht kaum Seegrund.</summary>
    public const int MinDepthDecimetres = 50;

    /// <summary>Nach einem Fehler versucht der Job es frühestens so viel später wieder.</summary>
    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromDays(1);

    /// <summary>Höchstens so viele Plätze pro Lauf. Ein Platz lädt einige MB bei swisstopo (`data-sources.md`, «Abrufe»).</summary>
    public const int SitesPerRun = 25;

    /// <summary>Mittlerer Seespiegel in m ü. M. pro See von swissBATHY3D, wie bei den Tiefenlinien (`tools/bathymetry/contours.cs`).</summary>
    public static readonly IReadOnlyDictionary<string, double> LakeLevels = new Dictionary<string, double>
    {
        ["aegerisee"] = 723.9,
        ["baldeggersee"] = 463.0,
        ["bielersee"] = 429.3,
        ["bodensee"] = 395.3,
        ["brienzersee"] = 563.7,
        ["hallwilersee"] = 448.7,
        ["lacdejoux"] = 1004.0,
        ["lacleman"] = 372.0,
        ["lacneuchatel"] = 429.3,
        ["lagomaggiore"] = 193.5,
        ["lungernsee"] = 688.0,
        ["murtensee"] = 429.3,
        ["rotsee"] = 419.0,
        ["sarnersee"] = 468.6,
        ["sempachersee"] = 503.8,
        ["silsersee"] = 1797.0,
        ["silvaplanersee"] = 1790.5,
        ["thunersee"] = 557.8,
        ["vierwaldstaettersee"] = 433.6,
        ["walensee"] = 419.0,
        ["zuerichsee"] = 405.9,
        ["zugersee"] = 413.6,
    };
}

/// <summary>Ergebnis der Berechnung für einen Platz.</summary>
public enum TerrainStatus
{
    /// <summary>Raster vorhanden, die 3D-Ansicht ist aktiv.</summary>
    Ready,

    /// <summary>Für diesen See gibt es kein swissBATHY3D.</summary>
    NoBathymetry,

    /// <summary>Zu wenig Seegrund oder Lücken im Ausschnitt.</summary>
    NotEnoughData,

    /// <summary>Die Moderation hat «3D neu rechnen» gewählt. Der Job rechnet beim nächsten Lauf.</summary>
    Requested,

    /// <summary>Fehler beim Laden oder Rechnen. Der Job versucht es nach <see cref="TerrainRules.RetryAfterFailure"/> wieder.</summary>
    Failed,
}
