using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.Features.Jobs.Commands;
using Tauchplaetze.Core.Features.Jobs.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Jobs;

/// <remarks>`cms.md`, «Jobs».</remarks>
public class JobsTests(SqlServer sql) : SqlTest(sql)
{
    [SqlFact]
    public async Task Ein_Lauf_ohne_Arbeit_erscheint_nicht_ein_Lauf_mit_Arbeit_und_ein_Fehler_schon()
    {
        // Arrange
        var admin = await Admin();

        // Act
        await Run(JobName.Discharge, JobResult.Idle);
        var afterIdle = await Runs(admin, JobName.Discharge);
        await Run(JobName.Discharge, JobResult.Done(("stations", 12)));
        Sql.Time.Now += TimeSpan.FromMinutes(1);
        var started = await Command<BeginJobRunCommand, DateTimeOffset>(new BeginJobRunCommand(JobName.Discharge));
        var whileRunning = Single(await Jobs(admin), JobName.Discharge);
        await Command<EndJobRunCommand, Unit>(new EndJobRunCommand(JobName.Discharge, started, JobResult.Failed("timeout")));
        var after = Single(await Jobs(admin), JobName.Discharge);

        // Assert
        Assert.Empty(afterIdle);
        Assert.NotNull(whileRunning.LastCheckedAt);
        Assert.Equal(started, whileRunning.RunningSince);
        Assert.Null(after.RunningSince);
        Assert.Equal((JobState.Failed, "timeout"), (after.State, after.LastRun!.Error));
        Assert.Equal((2, 1), (after.RunsLastDay, after.FailuresLastDay));
        Assert.Equal(started + JobSchedules.Discharge, after.NextRun);
        Assert.Equal([JobOutcome.Failed, JobOutcome.Succeeded], (await Runs(admin, JobName.Discharge)).Select(r => r.Outcome));
        Assert.Equal(12, (await Runs(admin, JobName.Discharge))[1].Counters["stations"]);
    }

    [SqlFact]
    public async Task Findet_eine_spaetere_Pruefung_nichts_zu_tun_ist_ein_alter_Fehler_erledigt()
    {
        // Arrange
        var admin = await Admin();
        await Run(JobName.Terrain, JobResult.Failed("swisstopo"));
        var failed = Single(await Jobs(admin), JobName.Terrain).State;
        Sql.Time.Now += JobSchedules.Terrain;

        // Act
        await Run(JobName.Terrain, JobResult.Idle);
        var later = Single(await Jobs(admin), JobName.Terrain);

        // Assert
        Assert.Equal(JobState.Failed, failed);
        Assert.Equal(JobState.Idle, later.State);
        Assert.Equal(JobOutcome.Failed, later.LastRun!.Outcome);
    }

    [SqlFact]
    public async Task Laeufe_aelter_als_30_Tage_loescht_der_naechste_Lauf_desselben_Jobs()
    {
        // Arrange
        var admin = await Admin();
        await Run(JobName.MediaPurge, JobResult.Done(("deleted", 1)));
        await Run(JobName.LakeLevel, JobResult.Done(("stations", 3)));
        Sql.Time.Now += JobRunRules.Retention + TimeSpan.FromDays(1);

        // Act
        await Run(JobName.MediaPurge, JobResult.Done(("deleted", 2)));

        // Assert
        Assert.Equal([2], (await Runs(admin, JobName.MediaPurge)).Select(r => r.Counters["deleted"]));
        Assert.Single(await Runs(admin, JobName.LakeLevel));
    }

    [SqlFact]
    public async Task Nur_Admins_sehen_die_Jobs_und_jeder_Job_erscheint_einmal()
    {
        // Arrange
        var admin = await Admin();

        // Act
        var jobs = await Jobs(admin);
        var forOthers = await Query<GetJobsQuery, IReadOnlyList<JobStatus>?>(new GetJobsQuery("unbekannt"));

        // Assert
        Assert.Null(forOthers);
        Assert.Equal(Enum.GetValues<JobName>(), jobs.Select(j => j.Job).Order());
        var susv = Single(jobs, JobName.Susv).NextRun!.Value;
        Assert.Equal(new TimeOnly(4, 30), TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(susv, TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich")).DateTime));
        Assert.InRange(susv - Sql.Time.GetUtcNow(), TimeSpan.Zero, TimeSpan.FromDays(1));
    }

    private async Task<string> Admin() =>
        (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];

    private async Task Run(JobName job, JobResult result)
    {
        var started = await Command<BeginJobRunCommand, DateTimeOffset>(new BeginJobRunCommand(job));
        await Command<EndJobRunCommand, Unit>(new EndJobRunCommand(job, started, result));
    }

    private async Task<IReadOnlyList<JobStatus>> Jobs(string admin) => (await Query<GetJobsQuery, IReadOnlyList<JobStatus>?>(new GetJobsQuery(admin)))!;

    private async Task<IReadOnlyList<JobRunEntry>> Runs(string admin, JobName job) =>
        (await Query<GetJobRunsQuery, IReadOnlyList<JobRunEntry>?>(new GetJobRunsQuery(admin, job)))!;

    private static JobStatus Single(IReadOnlyList<JobStatus> jobs, JobName job) => jobs.Single(j => j.Job == job);
}
