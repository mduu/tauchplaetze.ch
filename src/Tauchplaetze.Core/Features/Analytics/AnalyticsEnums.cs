namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>Art einer öffentlichen Seite in der Analyse (Story 011). In der Datenbank als Name gespeichert.</summary>
public enum PageKind
{
    Start,
    Directory,
    DiveSite,
    WaterBodies,
    WaterBody,
    Forecast,
    Echolot,
    About,
    Partner,
    Shipping,
    FillingStations,
    FillingStation,
    Other,
}

/// <summary>Geräteklasse aus dem User-Agent. In der Datenbank als Name gespeichert.</summary>
public enum DeviceClass
{
    Mobile,
    Tablet,
    Desktop,
}
