using Tauchplaetze.Core.CrossCutting.Text;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.FillingStations;

internal static class FillingStationRules
{
    public const int NameLength = 200;

    public const int UrlLength = 500;

    public const int TextLength = 4000;

    public const int PriceLength = 200;

    public const int LocalityLength = 100;

    public const int PostalCodeLength = 10;

    public const int PhoneLength = 30;

    public const int EmailLength = 200;

    /// <summary>Filter «alle Füllstationen» der Karte des SUSV.</summary>
    public const int SusvFilter = 15726;

    public const int ClubTag = 287;

    public const int SupporterTag = 457;

    public const int PublicTag = 24292;

    public const int MembersOnlyTag = 24290;

    public const int NitroxTag = 101308;

    /// <summary>Umkreis der Kachel «Nächste Füllstation» auf der Platzseite.</summary>
    public const double NearbyRadiusKm = 10;

    public const int NearbyCount = 2;

    public const int StaleAfterMonths = 12;

    /// <summary>
    /// Weniger Einträge gelten beim ersten Lauf als unvollständige Antwort: Sonst stünden die übrigen Stationen später als neue Einträge verborgen.
    /// Der SUSV führt 52 (22.12.2026).
    /// </summary>
    public const int MinInitialStations = 30;

    /// <summary>Der Abgleich mit dem SUSV läuft einmal pro Woche, ab Montag. Scheitert er, holt ihn der nächste Tag nach.</summary>
    public const DayOfWeek SyncDay = DayOfWeek.Monday;

    /// <summary>Für den Slug bleibt Platz für eine Nummer wie «-12».</summary>
    public const int SlugBaseLength = NameLength - 10;

    /// <summary>Sechs Stellen wie beim SUSV: Eine genauere Koordinate aus dem Seed gälte beim Abgleich als verschoben.</summary>
    public static double Coordinate(double degrees) => Math.Round(degrees, 6);

    public static bool IsSyncDue(DateOnly? lastSync, DateOnly today) =>
        lastSync is not { } last || last < today.AddDays(-(((int)today.DayOfWeek - (int)SyncDay + 7) % 7));

    /// <summary>Luft ist der Standard: Eine Station ohne Angaben zu Gasen oder mit Nitrox gilt als Station für Luft.</summary>
    public static bool Fills(IReadOnlyCollection<FillingGas> gases, FillingGas gas) =>
        gases.Contains(gas) || (gas == FillingGas.Air && (gases.Count == 0 || gases.Contains(FillingGas.Nitrox)));

    public static string SlugOf(string title, int susvId) => SlugOf(title, $"station-{susvId}");

    public static string SlugOf(string title, string fallback) =>
        Slugs.From(title) is { Length: > 0 } slug ? slug[..Math.Min(slug.Length, SlugBaseLength)].TrimEnd('-') : fallback;

    /// <summary>Hängt bei einem vergebenen Slug eine Nummer an und merkt sich den neuen in <paramref name="taken"/>.</summary>
    public static string FreeSlug(string slug, ISet<string> taken)
    {
        var candidate = slug;
        for (var number = 2; !taken.Add(candidate); number++)
        {
            candidate = $"{slug}-{number}";
        }

        return candidate;
    }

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

    private static readonly string[] SusvLinkTexts = ["Zur Website", "Accéder au site web", "Vai al sito web"];

    /// <summary>
    /// Die Karte des SUSV kürzt lange Texte mitten im Wort («Verfügbar si …») und hängt «Zur Website» an.
    /// Gezeigt wird der Text bis zum letzten ganzen Satz, ohne den Rest des Links.
    /// </summary>
    public static string? ReadableSusvText(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var readable = text.Trim();
        if (SusvLinkTexts.FirstOrDefault(l => readable.EndsWith(l, StringComparison.Ordinal)) is { } link)
        {
            readable = readable[..^link.Length].TrimEnd();
        }

        if (readable.EndsWith('…'))
        {
            var end = readable[..^1].LastIndexOfAny(['.', '!', '?']);
            readable = end > 0 ? readable[..(end + 1)] : readable;
        }

        return readable.Trim('…', ' ').Length > 0 ? readable : null;
    }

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

    /// <summary>
    /// Ohne Leerzeichen, Striche, Punkte, Schrägstriche und Klammern nur Ziffern, höchstens mit «+» am Anfang. Sonst kein Link.
    /// Nach einer Landesvorwahl fällt «(0)» weg: «+41 (0)44» wählt man als +4144.
    /// </summary>
    public static string? PhoneLinkOf(string? phone)
    {
        if (phone is null)
        {
            return null;
        }

        var number = phone.TrimStart().StartsWith('+') ? phone.Replace("(0)", "", StringComparison.Ordinal) : phone;
        var dial = new string([.. number.Where(c => c is not (' ' or '-' or '/' or '(' or ')' or '.'))]);
        return dial.Length >= 6 && (dial[0] == '+' ? dial[1..] : dial).All(char.IsAsciiDigit) ? dial : null;
    }

    public static bool IsStale(DateOnly? checkedAt, DateOnly today) => checkedAt is not { } date || date.AddMonths(StaleAfterMonths) < today;
}
