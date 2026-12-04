using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Mail.Queue;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.IndexNow;
using Tauchplaetze.Core.Features.Social;
using Tauchplaetze.Core.Features.Terrain;

namespace Tauchplaetze.Core.Features.Jobs.Queries;

/// <summary>Stand aller Jobs (`cms.md`, «Jobs»). Die Prognose aus ihren eigenen Läufen. Nur Admins, sonst <c>null</c>.</summary>
public record GetJobsQuery(string AdminId);

internal class GetJobsHandler(
    TauchplaetzeDbContext dbContext,
    AccountRoles roles,
    JobActivity activity,
    ForecastProgress forecastProgress,
    IOptions<ForecastSchedule> forecastSchedule,
    IOptions<IndexNowOptions> indexNow,
    IOptions<InstagramOptions> instagram,
    IMailQueue mailQueue,
    TerrainBacklog terrainBacklog,
    TimeProvider time,
    ILogger<GetJobsHandler> logger) : IQueryHandler<GetJobsQuery, IReadOnlyList<JobStatus>?>
{
    private static readonly TimeSpan LastDay = TimeSpan.FromDays(1);

    public async Task<IReadOnlyList<JobStatus>?> Handle(GetJobsQuery query, CancellationToken ct = default)
    {
        if (!(await roles.Of(query.AdminId)).CanAdminister)
        {
            return null;
        }

        var now = time.GetUtcNow();
        var since = now - LastDay;
        var lastRuns = await dbContext.JobRuns.AsNoTracking()
            .GroupBy(r => r.Job)
            .Select(g => g.OrderByDescending(r => r.StartedAt).First())
            .ToListAsync(ct);
        var lastDay = await dbContext.JobRuns.AsNoTracking()
            .Where(r => r.StartedAt >= since)
            .GroupBy(r => r.Job)
            .Select(g => new { Job = g.Key, Runs = g.Count(), Failures = g.Count(r => r.Outcome == JobOutcome.Failed) })
            .ToDictionaryAsync(g => g.Job, ct);
        var backlogs = await Backlogs(ct);

        var jobs = new List<JobStatus> { await Forecast(now, ct) };
        foreach (var job in Enum.GetValues<JobName>().Where(j => j != JobName.Forecast))
        {
            var schedule = JobSchedules.Of(job, forecastSchedule.Value, indexNow.Value);
            var state = activity.Of(job);
            var last = lastRuns.FirstOrDefault(r => r.Job == job);
            var day = lastDay.GetValueOrDefault(job);
            var enabled = job switch
            {
                JobName.IndexNow => indexNow.Value.IsActive,
                JobName.Instagram => instagram.Value.IsActive,
                _ => true,
            };
            var entry = last is null ? null : Entry(last);
            jobs.Add(new JobStatus(
                job,
                StateOf(enabled, state?.RunningSince, entry, state?.LastStartedAt),
                schedule,
                enabled,
                state?.RunningSince,
                null,
                entry,
                day?.Runs ?? 0,
                day?.Failures ?? 0,
                NextRun(schedule, state?.LastStartedAt, now),
                backlogs.GetValueOrDefault(job),
                state?.LastStartedAt));
        }

        return jobs;
    }

    /// <remarks>Liegt die letzte Prüfung ohne Arbeit nach dem letzten gespeicherten Lauf, ist der Job wieder in Ordnung.</remarks>
    internal static JobState StateOf(bool enabled, DateTimeOffset? runningSince, JobRunEntry? last, DateTimeOffset? lastCheckedAt) => (enabled, runningSince, last, lastCheckedAt) switch
    {
        (false, _, _, _) => JobState.Disabled,
        (_, not null, _, _) => JobState.Running,
        (_, _, { } run, { } checkedAt) when checkedAt > run.StartedAt => JobState.Idle,
        (_, _, { } run, _) => run.Outcome switch
        {
            JobOutcome.Succeeded => JobState.Succeeded,
            JobOutcome.Partial => JobState.Partial,
            JobOutcome.Skipped => JobState.Skipped,
            _ => JobState.Failed,
        },
        (_, _, null, not null) => JobState.Idle,
        _ => JobState.None,
    };

    internal static JobRunEntry Entry(JobRun run) =>
        new(run.StartedAt, run.FinishedAt, run.Outcome, JsonSerializer.Deserialize<Dictionary<string, int>>(run.Counters) ?? [], run.Error);

    private static DateTimeOffset? NextRun(JobSchedule schedule, DateTimeOffset? lastStartedAt, DateTimeOffset now) => schedule switch
    {
        { Kind: JobScheduleKind.Daily, Times: { Count: > 0 } times } => JobSchedules.NextDaily(now, times),
        { Kind: JobScheduleKind.Interval, Interval: { } interval } when lastStartedAt is { } last => last + interval,
        _ => null,
    };

    private async Task<JobStatus> Forecast(DateTimeOffset now, CancellationToken ct)
    {
        var runs = await dbContext.ForecastRuns.AsNoTracking().OrderByDescending(r => r.StartedAt).Take(1).ToListAsync(ct);
        var since = now - LastDay;
        var day = await dbContext.ForecastRuns.AsNoTracking().Where(r => r.StartedAt >= since)
            .GroupBy(_ => 1)
            .Select(g => new { Runs = g.Count(), Failures = g.Count(r => r.Status == ForecastRunStatus.Failed || r.Status == ForecastRunStatus.Aborted) })
            .FirstOrDefaultAsync(ct);
        var last = runs.FirstOrDefault();
        var isRunning = last is { Status: ForecastRunStatus.Running } && (forecastProgress.Of(last.Id) is not null || now - last.StartedAt <= ForecastRunTimes.AbortedAfter);
        var running = isRunning ? forecastProgress.Of(last!.Id) : null;
        var entry = last is null || isRunning ? null : new JobRunEntry(
            last.StartedAt,
            last.FinishedAt,
            Outcome(last),
            last.Sites is { } sites ? new Dictionary<string, int> { ["sites"] = sites } : [],
            null);
        var schedule = forecastSchedule.Value;
        var runningSince = isRunning ? last!.StartedAt : (DateTimeOffset?)null;
        return new JobStatus(
            JobName.Forecast,
            StateOf(true, runningSince, entry, null),
            JobSchedules.Of(JobName.Forecast, schedule, indexNow.Value),
            true,
            runningSince,
            running is null ? null : new JobProgress(running.SitesDone, running.Sites),
            entry,
            day?.Runs ?? 0,
            day?.Failures ?? 0,
            schedule.NextRun(now),
            null);
    }

    /// <remarks>Ein Lauf, der länger als <see cref="ForecastRunTimes.AbortedAfter"/> auf «läuft» steht, brach ab.</remarks>
    private static JobOutcome Outcome(ForecastRun run) => run.Status switch
    {
        ForecastRunStatus.Succeeded => JobOutcome.Succeeded,
        ForecastRunStatus.PartiallySucceeded => JobOutcome.Partial,
        _ => JobOutcome.Failed,
    };

    /// <remarks>Ist die Mail-Queue nicht erreichbar, fehlt nur ihr Rückstand.</remarks>
    private async Task<Dictionary<JobName, JobBacklog>> Backlogs(CancellationToken ct)
    {
        var backlogs = new Dictionary<JobName, JobBacklog>
        {
            [JobName.Terrain] = new JobBacklog((await terrainBacklog.Sites(ct)).Count, await terrainBacklog.LakeSites(ct)),
        };
        try
        {
            var mail = await mailQueue.Counts(ct);
            backlogs[JobName.MailQueue] = new JobBacklog(mail.Waiting);
            backlogs[JobName.DeadLetters] = new JobBacklog(mail.DeadLetters);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Mail queue counts for the jobs page failed");
        }

        return backlogs;
    }
}
