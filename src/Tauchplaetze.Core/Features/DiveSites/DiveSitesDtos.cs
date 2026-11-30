using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Features.DiveSites;

/// <summary>Ergebnis der Suche nach einem Platz über seinen Slug.</summary>
public abstract record DiveSiteLookup
{
    /// <summary>Der Platz ist öffentlich.</summary>
    public sealed record Found(DiveSiteDetails Site) : DiveSiteLookup;

    /// <summary>Der Slug hat sich geändert. Die Seite leitet mit 301 auf <paramref name="Slug"/> weiter.</summary>
    public sealed record Moved(string Slug) : DiveSiteLookup;

    /// <summary>Der Platz ist archiviert (410).</summary>
    public sealed record Gone : DiveSiteLookup;

    /// <summary>Kein öffentlicher Platz mit diesem Slug (404).</summary>
    public sealed record NotFound : DiveSiteLookup;
}

/// <summary>Ein öffentlicher Platz, mit dem Namen des Gewässers in der gewünschten Sprache, den sichtbaren Hinweisen (heute gültige zuerst, schwerster zuerst) und den Einstiegen.</summary>
public record DiveSiteDetails(
    Guid Id,
    string Slug,
    string Name,
    string WaterBodySlug,
    string WaterBodyName,
    WaterBodyType WaterBodyType,
    string? Municipality,
    string? Canton,
    double Latitude,
    double Longitude,
    byte ContentLevel,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<SiteNotice> Notices,
    IReadOnlyList<SiteEntryPoint> EntryPoints,
    SiteRatings? Ratings = null,
    IReadOnlyList<SiteSketchFeature>? Sketch = null,
    IReadOnlyList<PublicPhoto>? Photos = null,
    Guid? HeroMediaId = null,
    IReadOnlyList<string>? OtherNames = null,
    SiteTexts? Texts = null,
    bool HasDivingBan = false,
    int? MountainLakeElevation = null,
    IReadOnlyList<DateOnly>? ClosedDays = null,
    IReadOnlyList<SiteSusvProject>? SusvProjects = null,
    SiteSymbols? Symbols = null,
    SiteTerrainGrid? Terrain = null)
{
    public SiteSymbols SymbolList => Symbols ?? SiteSymbols.None;

    /// <summary>Bestätigte Projekte des SUSV an diesem Platz (Story 004). Sie ändern die Ausbaustufe nicht.</summary>
    public IReadOnlyList<SiteSusvProject> SusvProjectList => SusvProjects ?? [];

    /// <summary>Das Projekt des SUSV zu diesem Thema, falls bestätigt.</summary>
    public SiteSusvProject? SusvProject(SusvTopic topic) => SusvProjectList.FirstOrDefault(p => p.Topic == topic);

    /// <summary>Tage der Prognose (ab heute), an denen eine Sperrung gilt.</summary>
    public IReadOnlyList<DateOnly> ClosedDayList => ClosedDays ?? [];

    /// <summary>Weitere Namen («auch bekannt als»).</summary>
    public IReadOnlyList<string> OtherNameList => OtherNames ?? [];

    public IReadOnlyList<SiteSketchFeature> SketchList => Sketch ?? [];

    /// <summary>Die öffentlichen Fotos der freigegebenen Version, nach Abschnitt und Reihenfolge.</summary>
    public IReadOnlyList<PublicPhoto> PhotoList => Photos ?? [];

    /// <summary>Das Hero-Foto, falls gesetzt und öffentlich.</summary>
    public PublicPhoto? Hero => PhotoList.FirstOrDefault(p => p.Id == HeroMediaId);

    /// <summary>Wahr, wenn ausser Name, Koordinate und Gewässer nichts erfasst ist (`ux.md`, Hinweis «erst im Verzeichnis»).</summary>
    public bool IsDirectoryOnly =>
        (Ratings?.Rated.Count ?? 0) == 0 && (Texts?.IsEmpty ?? true) && PhotoList.Count == 0 && EntryPoints.Count == 0 && SketchList.Count == 0 && !HasDivingBan;
}

/// <summary>Die Texte eines Platzes in der gewünschten Sprache, pro Feld sonst auf Deutsch. Leer heisst nicht erfasst.</summary>
public record SiteTexts(SiteText? Underwater, SiteText? Surroundings, SiteText? Approach, SiteText? Hazards, SiteText? Facilities, SiteText? DivingBan)
{
    public bool IsEmpty => Underwater is null && Surroundings is null && Approach is null && Hazards is null && Facilities is null && DivingBan is null;
}

/// <summary>Ein Text. <paramref name="OnlyGerman"/>: die Sprache fehlt, der Text ist der deutsche. <paramref name="MachineTranslated"/>: automatisch übersetzt und noch nicht geprüft.</summary>
public record SiteText(string Text, bool OnlyGerman, bool MachineTranslated);

/// <summary>Ein Element der Tauchskizze mit der Beschriftung in der gewünschten Sprache, sonst auf Deutsch, sonst ohne.</summary>
public record SiteSketchFeature(SketchKind Kind, IReadOnlyList<SitePoint> Points, int? Depth, string? Label);

/// <summary>Ein Punkt in WGS84.</summary>
public record SitePoint(double Latitude, double Longitude);

/// <summary>Die Bewertungen eines Platzes, je 1 bis 5. Leer heisst «nicht bewertet» (`dive-site.md`, «Bewertungen»).</summary>
public record SiteRatings(byte? Difficulty, byte? Wall, byte? MarineLife, byte? Wrecks, byte? Current, byte? Surroundings)
{
    /// <summary>Nur bewertete Skalen in fester Reihenfolge. Schwierigkeit und Strömung sind Stufen, die übrigen Qualitäten.</summary>
    public IReadOnlyList<RatedScale> Rated =>
        new (RatingScale Scale, byte? Value)[]
            {
                (RatingScale.Difficulty, Difficulty),
                (RatingScale.Wall, Wall),
                (RatingScale.MarineLife, MarineLife),
                (RatingScale.Wrecks, Wrecks),
                (RatingScale.Current, Current),
                (RatingScale.Surroundings, Surroundings),
            }
            .Where(s => s.Value is >= 1 and <= 5)
            .Select(s => new RatedScale(s.Scale, s.Value!.Value, s.Scale is RatingScale.Difficulty or RatingScale.Current))
            .ToList();
}

/// <summary>Eine Bewertungsskala (`dive-site.md`, «Bewertungen»).</summary>
public enum RatingScale
{
    /// <summary>Schwierigkeit.</summary>
    Difficulty,

    /// <summary>Steilwand.</summary>
    Wall,

    /// <summary>UW-Leben.</summary>
    MarineLife,

    /// <summary>Wracks und Gegenstände.</summary>
    Wrecks,

    /// <summary>Strömung.</summary>
    Current,

    /// <summary>Umgebung.</summary>
    Surroundings,
}

/// <summary>Eine bewertete Skala. <see cref="IsLevel"/>: eine Stufe (mehr ist anspruchsvoller), sonst eine Qualität (mehr ist besser).</summary>
public record RatedScale(RatingScale Scale, byte Value, bool IsLevel);

/// <summary>
/// Ein sichtbarer Hinweis der Redaktion oder eine Einschränkung des SUSV (<see cref="Susv"/>), in der gewünschten Sprache.
/// Fehlt die Übersetzung, kommt er auf Deutsch (<see cref="GermanOnly"/>). <see cref="MachineTranslated"/>: Text des SUSV, automatisch übersetzt.
/// <see cref="Timing"/>: Stufe der Anzeige (`dive-site.md`, «Anzeige nach Zeitraum»). <see cref="Start"/> und <see cref="ValidUntil"/>:
/// der laufende oder nächste Zeitraum, bei <see cref="RecursYearly"/> mit dem Jahr dieses Zeitraums.
/// </summary>
public record SiteNotice(
    NoticeKind Kind,
    string Text,
    DateOnly? ValidUntil,
    bool GermanOnly,
    NoticeTiming Timing = NoticeTiming.Today,
    DateOnly? Start = null,
    bool RecursYearly = false,
    SiteNoticeSusv? Susv = null,
    bool MachineTranslated = false);

/// <summary>Ein Projekt des SUSV am Platz: Thema und Link auf die Seite des Eintrags bei susv.ch, in der Sprache der Seite, sonst auf Deutsch.</summary>
public record SiteSusvProject(SusvTopic Topic, string DetailUrl);

/// <summary>Herkunft SUSV: Titel und Link auf die Seite des Eintrags bei susv.ch, in der Sprache der Seite, sonst auf Deutsch.</summary>
public record SiteNoticeSusv(string Title, string DetailUrl);

/// <summary>Ein Einstieg mit dem Namen in der gewünschten Sprache, sonst auf Deutsch, sonst ohne Namen.</summary>
public record SiteEntryPoint(EntryPointKind Kind, double Latitude, double Longitude, string? Name);

/// <summary>
/// Höhenraster der 3D-Ansicht (Story 007): Datei unter `/3d/`, Ecke im Südwesten in LV95, Punkte pro Kante, Abstand in Metern.
/// <see cref="File"/> ist <c>null</c>, wenn der Job den Platz gerechnet hat, aber kein Raster entstand.
/// </summary>
public record SiteTerrainGrid(string? File, int East, int North, int Points, double Cell);
