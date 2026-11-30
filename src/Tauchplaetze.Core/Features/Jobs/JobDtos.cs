namespace Tauchplaetze.Core.Features.Jobs;

/// <summary>Die Jobs im Worker (`cms.md`, «Jobs»). In der Datenbank als Name gespeichert.</summary>
public enum JobName
{
    Forecast,
    Discharge,
    LakeLevel,
    Susv,
    SusvTranslation,
    MailQueue,
    DeadLetters,
    IndexNow,
    Terrain,
    MediaPurge,
    UnconfirmedAccounts,
}

/// <summary>Ergebnis eines Laufs. <see cref="Idle"/>: nichts zu tun, wird nicht gespeichert.</summary>
public enum JobOutcome
{
    Succeeded,
    Partial,
    Failed,
    Skipped,
    Idle,
}

/// <summary>Ergebnis eines Laufs mit Zählern (z.B. «checked» 5) oder dem Fehler.</summary>
public record JobResult(JobOutcome Outcome, IReadOnlyDictionary<string, int> Counters, string? Error = null)
{
    /// <summary>Nichts zu tun. Der Lauf erscheint nicht in der Liste.</summary>
    public static readonly JobResult Idle = new(JobOutcome.Idle, new Dictionary<string, int>());

    public static JobResult Done(params (string Name, int Value)[] counters) => new(JobOutcome.Succeeded, counters.ToDictionary(c => c.Name, c => c.Value));

    /// <summary>Ein anderer Lauf hielt den Lock.</summary>
    public static JobResult Skipped() => new(JobOutcome.Skipped, new Dictionary<string, int>());

    public static JobResult Failed(string error, params (string Name, int Value)[] counters) =>
        new(JobOutcome.Failed, counters.ToDictionary(c => c.Name, c => c.Value), error);
}

/// <summary>Wann ein Job läuft. <see cref="Interval"/> bei <see cref="JobScheduleKind.Interval"/>, <see cref="Times"/> (Lokalzeit Schweiz) bei <see cref="JobScheduleKind.Daily"/>.</summary>
public record JobSchedule(JobScheduleKind Kind, TimeSpan? Interval = null, IReadOnlyList<TimeOnly>? Times = null);

public enum JobScheduleKind
{
    Interval,
    Daily,
    Continuous,
    OnDemand,
}

/// <summary>Ein Lauf eines Jobs.</summary>
public record JobRunEntry(DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, JobOutcome Outcome, IReadOnlyDictionary<string, int> Counters, string? Error);

/// <summary>Offene Arbeit: <see cref="Open"/> von <see cref="Total"/> (falls bekannt). Bei der Mail-Queue zusätzlich die Dead Letters.</summary>
public record JobBacklog(int Open, int? Total = null, int? DeadLetters = null);

/// <summary>Fortschritt eines laufenden Laufs: <see cref="Done"/> von <see cref="Total"/>.</summary>
public record JobProgress(int Done, int Total);

/// <summary>
/// Stand eines Jobs für die Plattform. <see cref="Enabled"/> false: per Konfiguration aus.
/// <see cref="LastCheckedAt"/>: letzter Start in diesem Prozess, auch ohne Arbeit.
/// </summary>
public record JobStatus(
    JobName Job,
    JobSchedule Schedule,
    bool Enabled,
    DateTimeOffset? RunningSince,
    JobProgress? Progress,
    JobRunEntry? LastRun,
    int RunsLastDay,
    int FailuresLastDay,
    DateTimeOffset? NextRun,
    JobBacklog? Backlog,
    DateTimeOffset? LastCheckedAt = null);
