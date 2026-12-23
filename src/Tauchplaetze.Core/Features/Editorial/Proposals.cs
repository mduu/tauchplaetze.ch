namespace Tauchplaetze.Core.Features.Editorial;

internal static class Proposals
{
    /// <summary>Höchstens so viele offene Vorschläge pro Konto (`cms.md`, «Schutz gegen Missbrauch»).</summary>
    public const int MaxPending = 20;

    /// <summary>
    /// Felder, die nur Moderation und Admin ändern: Slug, Gewässer, Prognose aus, Satellitenpunkt, BAFU-Station, Schwellen des Abflusses.
    /// Bei Mitwirkenden gelten die Werte der aktuellen Version.
    /// </summary>
    public static DiveSiteContent ProtectModeratorFields(DiveSiteContent proposed, DiveSiteContent current) => proposed with
    {
        Slug = current.Slug,
        WaterBodyId = current.WaterBodyId,
        ForecastDisabled = current.ForecastDisabled,
        SatelliteLatitude = current.SatelliteLatitude,
        SatelliteLongitude = current.SatelliteLongitude,
        InflowStationOverride = current.InflowStationOverride,
        Discharge = current.Discharge,
    };

    /// <summary>
    /// Ein Text, den jemand ändert, ist nicht mehr automatisch übersetzt (`i18n.md`, «Maschinelle Übersetzung»).
    /// Ausnahme: Der Text ist genau eine Übersetzung der Claude API (<paramref name="machineTranslatedCultures"/>).
    /// </summary>
    public static DiveSiteContent ClearMachineTranslationOfEditedTexts(DiveSiteContent proposed, DiveSiteContent current, IReadOnlySet<string> machineTranslatedCultures) => proposed with
    {
        Translations = [.. proposed.Translations.Select(text => text.IsMachineTranslated && IsEdited(text, current.TextIn(text.Culture)) && !machineTranslatedCultures.Contains(text.Culture)
            ? text with { IsMachineTranslated = false }
            : text)],
    };

    /// <summary>Wie bei den Plätzen: Wer einen Text einer Füllstation ändert, hebt «automatisch übersetzt» auf, ausser er ist genau eine Übersetzung der Claude API.</summary>
    public static FillingStationContent ClearMachineTranslationOfEditedTexts(FillingStationContent proposed, FillingStationContent current, IReadOnlySet<string> machineTranslatedCultures) => proposed with
    {
        Translations = [.. proposed.Translations.Select(text => text.IsMachineTranslated && IsEdited(text, current.Translations.FirstOrDefault(t => t.Culture == text.Culture)) && !machineTranslatedCultures.Contains(text.Culture)
            ? text with { IsMachineTranslated = false }
            : text)],
    };

    public static FillingStationContent WithoutMachineTranslation(FillingStationContent proposed) => proposed with
    {
        Translations = [.. proposed.Translations.Select(text => text with { IsMachineTranslated = false })],
    };

    private static bool IsEdited(StationTexts text, StationTexts? before) =>
        before is null
        || Differs(text.FillingHours, before.FillingHours)
        || Differs(text.ShopHours, before.ShopHours)
        || Differs(text.AccessDetails, before.AccessDetails)
        || Differs(text.Requirements, before.Requirements)
        || Differs(text.Instructions, before.Instructions)
        || Differs(text.Directions, before.Directions);

    private static bool IsEdited(DiveSiteContentTranslation text, DiveSiteContentTranslation? before) =>
        before is null
        || Differs(text.UnderwaterDescription, before.UnderwaterDescription)
        || Differs(text.SurroundingsInfo, before.SurroundingsInfo)
        || Differs(text.ApproachInfo, before.ApproachInfo)
        || Differs(text.HazardsInfo, before.HazardsInfo)
        || Differs(text.FacilitiesInfo, before.FacilitiesInfo)
        || Differs(text.DivingBanNote, before.DivingBanNote);

    private static bool Differs(string? a, string? b) => (string.IsNullOrWhiteSpace(a) ? null : a.Trim()) != (string.IsNullOrWhiteSpace(b) ? null : b.Trim());
}
