using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Web.Features.FillingStations;

/// <summary>Bearbeitbare Öffnungszeiten in fester Form.</summary>
public class HoursForm
{
    public static readonly IReadOnlyList<DayOfWeek> Days =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    public bool AlwaysOpen { get; set; }

    public Dictionary<DayOfWeek, List<WindowForm>> Week { get; } = Days.ToDictionary(d => d, _ => new List<WindowForm>());

    public List<HoursExceptionForm> Exceptions { get; } = [];

    public static HoursForm From(OpeningHours? hours)
    {
        var form = new HoursForm { AlwaysOpen = hours?.AlwaysOpen ?? false };
        foreach (var day in hours?.Week ?? [])
        {
            form.Week[day.Day].AddRange(day.Windows.Select(WindowForm.Of));
        }

        form.Exceptions.AddRange((hours?.Exceptions ?? []).Select(HoursExceptionForm.Of));
        return form;
    }

    public void CopyMondayToFriday()
    {
        foreach (var day in Days.Skip(1).Take(4))
        {
            Week[day].Clear();
            Week[day].AddRange(Week[DayOfWeek.Monday].Select(w => new WindowForm { From = w.From, To = w.To }));
        }
    }

    public OpeningHours ToContent() => new(
        AlwaysOpen,
        AlwaysOpen ? [] : [.. Week.Select(d => new DayHours(d.Key, WindowForm.ToContent(d.Value))).Where(d => d.Windows.Count > 0)],
        [.. Exceptions.Select(e => e.ToContent())]);
}

public class WindowForm
{
    public TimeOnly? From { get; set; }

    public TimeOnly? To { get; set; }

    /// <summary>Ende vor dem Beginn: Der Core meldet damit ein halb ausgefülltes Zeitfenster als Fehler.</summary>
    private static readonly TimeWindow Incomplete = new(new TimeOnly(23, 59), new TimeOnly(0, 1));

    public static WindowForm Of(TimeWindow window) => new() { From = window.From, To = window.To };

    public static IReadOnlyList<TimeWindow> ToContent(IEnumerable<WindowForm> windows) =>
        [.. windows.Where(w => w.From is not null || w.To is not null).Select(w => w is { From: { } from, To: { } to } ? new TimeWindow(from, to) : Incomplete)];
}

public class HoursExceptionForm
{
    public DateTime? From { get; set; }

    /// <summary>Leer: nur der erste Tag.</summary>
    public DateTime? Until { get; set; }

    /// <summary>Leer: geschlossen.</summary>
    public List<WindowForm> Windows { get; } = [];

    public static HoursExceptionForm Of(HoursException exception)
    {
        var form = new HoursExceptionForm { From = exception.From.ToDateTime(default), Until = exception.Until.ToDateTime(default) };
        form.Windows.AddRange(exception.Windows.Select(WindowForm.Of));
        return form;
    }

    /// <summary>Ohne ersten Tag liegt das Ende vor dem Beginn, und der Core meldet den Fehler.</summary>
    public HoursException ToContent() => new(
        From is { } from ? DateOnly.FromDateTime(from) : DateOnly.MaxValue,
        (Until ?? From) is { } until ? DateOnly.FromDateTime(until) : DateOnly.MinValue,
        WindowForm.ToContent(Windows));
}
