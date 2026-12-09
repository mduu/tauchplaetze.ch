using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.IndexNow;

namespace Tauchplaetze.Core.Features.Jobs;

/// <summary>Die Zeitpläne der Jobs an einem Ort: Die Worker laufen danach, die Plattform zeigt sie (`cms.md`, «Jobs»).</summary>
public static class JobSchedules
{
    public static readonly TimeSpan Discharge = TimeSpan.FromMinutes(30);

    public static readonly TimeSpan LakeLevel = TimeSpan.FromHours(1);

    public static readonly TimeSpan Terrain = TimeSpan.FromMinutes(5);

    public static readonly TimeSpan DeadLetters = TimeSpan.FromMinutes(15);

    /// <summary>Flush der Analyse in die Datenbank (Story 011). Kein Job der Plattform: Er läuft ohne Meldung an «Jobs».</summary>
    public static readonly TimeSpan UsageFlush = TimeSpan.FromMinutes(1);

    public static readonly TimeOnly Susv = new(4, 30);

    public static readonly TimeOnly MediaPurge = new(3, 30);

    public static readonly TimeOnly UnconfirmedAccounts = new(3, 45);

    /// <summary>
    /// Nach den Prognose-Läufen (Story 009). Der zweite Termin holt nach, was am Morgen scheiterte.
    /// Der Abend gehört dem Echolot (Story 010).
    /// </summary>
    public static readonly TimeOnly[] Instagram = [new(7, 0), new(13, 30), new(19, 0)];

    /// <summary>Der nächste Termin nach <paramref name="now"/> zu einer der Lokalzeiten <paramref name="times"/> (Schweiz).</summary>
    public static DateTimeOffset NextDaily(DateTimeOffset now, IReadOnlyList<TimeOnly> times) => SwissTime.NextAt(now, times);

    internal static JobSchedule Of(JobName job, ForecastSchedule forecast, IndexNowOptions indexNow) => job switch
    {
        JobName.Forecast => new JobSchedule(JobScheduleKind.Daily, Times: forecast.Times),
        JobName.Discharge => new JobSchedule(JobScheduleKind.Interval, Discharge),
        JobName.LakeLevel => new JobSchedule(JobScheduleKind.Interval, LakeLevel),
        JobName.Terrain => new JobSchedule(JobScheduleKind.Interval, Terrain),
        JobName.DeadLetters => new JobSchedule(JobScheduleKind.Interval, DeadLetters),
        JobName.IndexNow => new JobSchedule(JobScheduleKind.Interval, indexNow.Interval),
        JobName.Susv => new JobSchedule(JobScheduleKind.Daily, Times: [Susv]),
        JobName.MediaPurge => new JobSchedule(JobScheduleKind.Daily, Times: [MediaPurge]),
        JobName.UnconfirmedAccounts => new JobSchedule(JobScheduleKind.Daily, Times: [UnconfirmedAccounts]),
        JobName.Instagram => new JobSchedule(JobScheduleKind.Daily, Times: Instagram),
        JobName.MailQueue => new JobSchedule(JobScheduleKind.Continuous),
        JobName.SusvTranslation => new JobSchedule(JobScheduleKind.OnDemand),
        _ => throw new ArgumentOutOfRangeException(nameof(job), job, "Job without schedule"),
    };
}
