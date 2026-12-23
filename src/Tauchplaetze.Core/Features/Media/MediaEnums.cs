using Tauchplaetze.Core.Features.Editorial;

namespace Tauchplaetze.Core.Features.Media;

/// <summary>Abschnitt der Platzseite, zu dem ein Foto gehört (`dive-site.md`, «Bilder pro Abschnitt»). Über Wasser heisst Umgebung oder Anfahrt.</summary>
public enum MediaSection
{
    /// <summary>Unter Wasser.</summary>
    Underwater = 0,

    /// <summary>Umgebung, über Wasser.</summary>
    Surroundings = 1,

    /// <summary>Anfahrt und Parkplatz.</summary>
    Approach = 2,

    /// <summary>Ein Einstieg.</summary>
    EntryPoint = 3,

    /// <summary>Gefahren.</summary>
    Hazards = 4,

    /// <summary>Eine Füllstation selbst, etwa Eingang und Füllanlage.</summary>
    Station = 5,

    PriceList = 6,

    /// <summary>Anleitung zum Füllen.</summary>
    Instructions = 7,
}

/// <summary>Ein Platz und eine Füllstation haben andere Abschnitte. Die Reihenfolge gilt auch in der Auswahl.</summary>
public static class MediaSections
{
    public static readonly IReadOnlyList<MediaSection> OfDiveSites = [MediaSection.Underwater, MediaSection.Surroundings, MediaSection.Approach, MediaSection.EntryPoint, MediaSection.Hazards];

    public static readonly IReadOnlyList<MediaSection> OfFillingStations = [MediaSection.Station, MediaSection.PriceList, MediaSection.Instructions, MediaSection.Approach];

    public static IReadOnlyList<MediaSection> Of(RevisionSubject subject) => subject == RevisionSubject.FillingStation ? OfFillingStations : OfDiveSites;
}

/// <summary>Art eines Mediums. Im MVP gibt es nur Fotos.</summary>
public enum MediaKind
{
    /// <summary>Foto.</summary>
    Photo = 0,

    /// <summary>Video (später).</summary>
    Video = 1,
}
