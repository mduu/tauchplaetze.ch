using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tauchplaetze.Core.Features.FillingStations;

internal static class OpeningHoursRules
{
    public const int MaxWindowsPerDay = 4;

    public const int MaxExceptions = 40;

    /// <summary>Eine Woche und heute: So findet die Seite auch bei einem Tag pro Woche den nächsten Termin.</summary>
    public const int UpcomingDays = 8;

    private static readonly TimeWindow WholeDay = new(TimeOnly.MinValue, TimeOnly.MinValue);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static string ToJson(OpeningHours hours) => JsonSerializer.Serialize(hours, JsonOptions);

    public static OpeningHours FromJson(string json) => JsonSerializer.Deserialize<OpeningHours>(json, JsonOptions)!;

    /// <summary>Gleiche Zeiten ergeben dasselbe JSON: Montag zuerst, Zeitfenster und Ausnahmen der Reihe nach. Ohne Angaben <c>null</c>.</summary>
    public static OpeningHours? Normalize(OpeningHours? hours)
    {
        if (hours is null)
        {
            return null;
        }

        IReadOnlyList<DayHours> week = hours.AlwaysOpen
            ? []
            : [.. hours.Week.Where(d => d.Windows.Count > 0).OrderBy(d => ((int)d.Day + 6) % 7).Select(d => d with { Windows = Sorted(d.Windows) })];
        IReadOnlyList<HoursException> exceptions = [.. hours.Exceptions.OrderBy(e => e.From).Select(e => e with { Windows = Sorted(e.Windows) })];
        return hours.AlwaysOpen || week.Count > 0 || exceptions.Count > 0 ? new OpeningHours(hours.AlwaysOpen, week, exceptions) : null;
    }

    public static bool IsValid(OpeningHours? hours) =>
        hours is null
        || (hours.Week.All(d => Enum.IsDefined(d.Day) && AreValid(d.Windows))
            && hours.Week.DistinctBy(d => d.Day).Count() == hours.Week.Count
            && hours.Exceptions.Count <= MaxExceptions
            && hours.Exceptions.All(e => e.From <= e.Until && AreValid(e.Windows))
            && AreApart(hours.Exceptions));

    /// <summary>Die Tage ab <paramref name="today"/>. Leer, wenn weder Wochenplan noch «rund um die Uhr» erfasst ist: Dann ist nicht bekannt, ob offen ist.</summary>
    public static IReadOnlyList<OpenDay> Upcoming(OpeningHours? hours, DateOnly today) =>
        hours is null || (!hours.AlwaysOpen && hours.Week.Count == 0)
            ? []
            : [.. Enumerable.Range(0, UpcomingDays).Select(today.AddDays).Select(date => new OpenDay(date, On(hours, date)))];

    public static OpeningHours? WithoutPastExceptions(OpeningHours? hours, DateOnly today) =>
        Normalize(hours is null ? null : hours with { Exceptions = [.. hours.Exceptions.Where(e => e.Until >= today)] });

    private static IReadOnlyList<TimeWindow> On(OpeningHours hours, DateOnly date) =>
        hours.Exceptions.FirstOrDefault(e => e.From <= date && date <= e.Until)?.Windows
        ?? (hours.AlwaysOpen ? [WholeDay] : hours.Week.FirstOrDefault(d => d.Day == date.DayOfWeek)?.Windows ?? []);

    private static IReadOnlyList<TimeWindow> Sorted(IReadOnlyList<TimeWindow> windows) => [.. windows.OrderBy(w => w.From)];

    private static bool AreValid(IReadOnlyList<TimeWindow> windows)
    {
        var sorted = Sorted(windows);
        return windows.Count <= MaxWindowsPerDay
               && sorted.All(w => w.From < w.To || w.To == TimeOnly.MinValue)
               && sorted.Zip(sorted.Skip(1)).All(pair => pair.First.To != TimeOnly.MinValue && pair.First.To <= pair.Second.From);
    }

    private static bool AreApart(IReadOnlyList<HoursException> exceptions)
    {
        var sorted = exceptions.OrderBy(e => e.From).ToList();
        return sorted.Zip(sorted.Skip(1)).All(pair => pair.First.Until < pair.Second.From);
    }
}
