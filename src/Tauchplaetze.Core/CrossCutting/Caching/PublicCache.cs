using Tauchplaetze.Core.CrossCutting.Time;

namespace Tauchplaetze.Core.CrossCutting.Caching;

/// <summary>Tags der Caches für öffentliche Seiten (`architecture.md`, «Caching»). Output Cache und Daten-Cache verwenden dieselben.</summary>
public static class PublicCacheTags
{
    /// <summary>Alles im Cache.</summary>
    public const string All = "public";

    /// <summary>Messwerte des Abfluss-Jobs.</summary>
    public const string Discharge = "discharge";

    /// <summary>Pegel der Seestationen.</summary>
    public const string LakeLevel = "lake-level";
}

/// <summary>Einstellungen der Caches für öffentliche Seiten (`OutputCache`): Output Cache und Daten-Cache.</summary>
public class PublicCacheOptions
{
    public const string Section = "OutputCache";

    /// <summary>Wie lange ein Eintrag höchstens gilt. 0 schaltet beide Caches aus.</summary>
    public int Minutes { get; set; } = 60;

    /// <summary>Die Dauer bis zum Ablauf: <paramref name="maximum"/>, höchstens bis Mitternacht (Schweizer Zeit). Sonst stimmt «heute» nicht mehr.</summary>
    public static TimeSpan Lifetime(DateTimeOffset now, TimeSpan maximum)
    {
        var untilMidnight = SwissTime.ToUtc(SwissTime.DayOf(now).AddDays(1), 0) - now;
        return untilMidnight < maximum ? untilMidnight : maximum;
    }
}

/// <summary>Ein Cache für öffentliche Seiten, den Commands leeren (<see cref="CommandCacheEviction"/>).</summary>
public interface IPublicCache
{
    /// <summary>Nimmt alle Einträge mit dem Tag <paramref name="tag"/> aus dem Cache.</summary>
    Task Evict(string tag, CancellationToken ct);
}
