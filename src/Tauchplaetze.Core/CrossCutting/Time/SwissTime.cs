namespace Tauchplaetze.Core.CrossCutting.Time;

/// <summary>Lokalzeit Europe/Zurich. Prognosetage sind Schweizer Kalendertage (`datastructure.md`, Grundregeln).</summary>
internal static class SwissTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

    /// <summary>Der nächste Termin nach <paramref name="now"/> zu einer der Lokalzeiten <paramref name="times"/>, über Mitternacht und Zeitumstellung hinweg.</summary>
    public static DateTimeOffset NextAt(DateTimeOffset now, IReadOnlyList<TimeOnly> times)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Zone).DateTime);
        return Enumerable.Range(0, 2)
            .SelectMany(offset => times.Select(t => today.AddDays(offset).ToDateTime(t)))
            .Select(candidate => new DateTimeOffset(candidate, Zone.GetUtcOffset(candidate)))
            .Where(candidate => candidate > now)
            .Min();
    }

    public static DateOnly Today(TimeProvider time) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), Zone).DateTime);

    public static DateTimeOffset ToUtc(DateOnly day, int localHour)
    {
        var local = day.ToDateTime(new TimeOnly(localHour, 0));
        return new DateTimeOffset(local, Zone.GetUtcOffset(local)).ToUniversalTime();
    }

    public static TimeOnly TimeOf(DateTimeOffset time) => TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, Zone).DateTime);

    public static DateTime Local(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, Zone).DateTime;

    public static DateOnly DayOf(DateTimeOffset time) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, Zone).DateTime);
}
