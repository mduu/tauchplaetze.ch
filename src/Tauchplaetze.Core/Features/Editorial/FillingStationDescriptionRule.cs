namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Wann eine Füllstation als beschrieben gilt (`cms.md`, «Erste Beschreibung»).</summary>
internal static class FillingStationDescriptionRule
{
    /// <summary>
    /// Mindestens eine Angabe, die beim Füllen hilft: Öffnungszeiten der Füllanlage, ein Preis, Zugang, Voraussetzungen, Anleitung oder Anfahrt.
    /// Maschinell übersetzte Texte, Kontakt, Gase ohne Preis, Öffnungszeiten des Shops, Fotos und der Text des SUSV zählen nicht.
    /// </summary>
    public static bool IsDescribed(FillingStationContent content) =>
        content.FillingPlan is not null
        || content.Gases.Any(g => g.Prices.Any(p => !string.IsNullOrWhiteSpace(p.Text)))
        || content.Translations.Any(t => !t.IsMachineTranslated
            && new[] { t.FillingHours, t.AccessDetails, t.Requirements, t.Instructions, t.Directions }.Any(text => !string.IsNullOrWhiteSpace(text)));
}
