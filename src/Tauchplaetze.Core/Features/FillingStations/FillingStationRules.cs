using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.FillingStations;

/// <summary>Regeln der Füllstationen (Story 016).</summary>
internal static class FillingStationRules
{
    public const int NameLength = 200;

    public const int UrlLength = 500;

    public const int TextLength = 4000;

    /// <summary>Filter «alle Füllstationen» der Karte des SUSV.</summary>
    public const int SusvFilter = 15726;

    public const int ClubTag = 287;

    public const int SupporterTag = 457;

    public const int PublicTag = 24292;

    public const int MembersOnlyTag = 24290;

    public const int NitroxTag = 101308;

    /// <summary>Umkreis der Kachel «Nächste Füllstation» auf der Platzseite.</summary>
    public const double NearbyRadiusKm = 10;

    /// <summary>So viele Stationen zeigt die Kachel höchstens.</summary>
    public const int NearbyCount = 2;

    /// <summary>So viele Plätze zeigt die Seite einer Station.</summary>
    public const int NearestSitesCount = 3;

    /// <summary>Älter als so viele Monate gilt die Prüfung als alt.</summary>
    public const int StaleAfterMonths = 12;

    /// <summary>Der Abgleich mit dem SUSV läuft einmal pro Woche, am Montag.</summary>
    public const DayOfWeek SyncDay = DayOfWeek.Monday;

    /// <summary>«Club/Verein» wird Club, «Supporter» ohne «Club/Verein» Shop, sonst anderer.</summary>
    public static FillingStationOperator OperatorOf(IReadOnlyCollection<int> tags) =>
        tags.Contains(ClubTag) ? FillingStationOperator.Club
        : tags.Contains(SupporterTag) ? FillingStationOperator.Shop
        : FillingStationOperator.Other;

    /// <summary>Ohne Tag zum Zugang gilt «unbekannt». Tragen beide Tags, gilt «für alle».</summary>
    public static FillingStationAccess AccessOf(IReadOnlyCollection<int> tags) =>
        tags.Contains(PublicTag) ? FillingStationAccess.Public
        : tags.Contains(MembersOnlyTag) ? FillingStationAccess.MembersOnly
        : FillingStationAccess.Unknown;

    public static IReadOnlyList<FillingGas> GasesOf(IReadOnlyCollection<int> tags) =>
        tags.Contains(NitroxTag) ? [FillingGas.Nitrox] : [];

    /// <summary>Eine Aussenfüllanlage nur, wenn der deutsche Text des SUSV sie nennt.</summary>
    public static bool MentionsOutdoorFilling(string? text) =>
        text is not null && (text.Contains("aussenfüll", StringComparison.OrdinalIgnoreCase) || text.Contains("außenfüll", StringComparison.OrdinalIgnoreCase));

    public static SusvAttribution AttributionOf(FillingStation station) => station switch
    {
        { SusvId: null } or { SusvAttributionRemoved: true } => SusvAttribution.None,
        _ when station.Name == station.SusvName
               && station.Locality == station.SusvLocality
               && station.WebsiteUrl == station.SusvWebsiteUrl
               && station.Access == station.SusvAccess => SusvAttribution.FromSusv,
        _ => SusvAttribution.BasedOnSusv,
    };

    public static bool IsStale(DateOnly? checkedAt, DateOnly today) => checkedAt is not { } date || date.AddMonths(StaleAfterMonths) < today;
}
