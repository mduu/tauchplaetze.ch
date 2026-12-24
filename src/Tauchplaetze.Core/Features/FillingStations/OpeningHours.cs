namespace Tauchplaetze.Core.Features.FillingStations;

/// <summary>
/// Öffnungszeiten in fester Form (Story 016, «Öffnungszeiten in fester Form»): Wochenplan oder rund um die Uhr, dazu Ausnahmen mit Datum.
/// Ein Wochentag ohne Eintrag ist geschlossen. Was nicht hineinpasst, steht als Text bei der Station.
/// </summary>
public record OpeningHours(bool AlwaysOpen, IReadOnlyList<DayHours> Week, IReadOnlyList<HoursException> Exceptions)
{
    public const int MaxWindowsPerDay = 4;

    public const int MaxExceptions = 40;
}

public record DayHours(DayOfWeek Day, IReadOnlyList<TimeWindow> Windows);

/// <summary>Gilt an jedem Tag von <see cref="From"/> bis und mit <see cref="Until"/> anstelle des Wochenplans. Ohne Zeitfenster geschlossen.</summary>
public record HoursException(DateOnly From, DateOnly Until, IReadOnlyList<TimeWindow> Windows);

/// <summary>Ein Zeitfenster am selben Tag. <see cref="To"/> um 00:00 heisst bis Mitternacht.</summary>
public record TimeWindow(TimeOnly From, TimeOnly To);

/// <summary>Was an einem Schweizer Kalendertag gilt, Ausnahmen eingerechnet. Ohne Zeitfenster geschlossen.</summary>
public record OpenDay(DateOnly Date, IReadOnlyList<TimeWindow> Windows);
