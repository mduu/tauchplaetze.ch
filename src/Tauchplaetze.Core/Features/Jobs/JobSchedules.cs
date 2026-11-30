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

    public static readonly TimeOnly Susv = new(4, 30);

    public static readonly TimeOnly MediaPurge = new(3, 30);

    public static readonly TimeOnly UnconfirmedAccounts = new(3, 45);

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

    /// <summary>Der nächste Termin nach <paramref name="now"/> zu einer der Lokalzeiten <paramref name="times"/>.</summary>
    public static DateTimeOffset NextDaily(DateTimeOffset now, IReadOnlyList<TimeOnly> times)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Zone).DateTime);
        return Enumerable.Range(0, 2)
            .SelectMany(offset => times.Select(t => today.AddDays(offset).ToDateTime(t)))
            .Select(candidate => new DateTimeOffset(candidate, Zone.GetUtcOffset(candidate)))
            .Where(candidate => candidate > now)
            .Min();
    }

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
        JobName.MailQueue => new JobSchedule(JobScheduleKind.Continuous),
        _ => new JobSchedule(JobScheduleKind.OnDemand),
    };
}
