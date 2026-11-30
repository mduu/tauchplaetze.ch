using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Jobs.Commands;

/// <summary>
/// Meldet das Ende eines Laufs. Speichert ihn, ausser ohne Arbeit (<see cref="JobOutcome.Idle"/>), und löscht Läufe desselben Jobs,
/// die älter als <see cref="JobRunRules.Retention"/> sind.
/// </summary>
public record EndJobRunCommand(JobName Job, DateTimeOffset StartedAt, JobResult Result);

internal class EndJobRunHandler(TauchplaetzeDbContext dbContext, JobActivity activity, TimeProvider time) : ICommandHandler<EndJobRunCommand, Unit>
{
    public async Task<Unit> Handle(EndJobRunCommand command, CancellationToken ct = default)
    {
        activity.End(command.Job);
        if (command.Result.Outcome == JobOutcome.Idle)
        {
            return Unit.Value;
        }

        var now = time.GetUtcNow();
        dbContext.JobRuns.Add(new JobRun
        {
            Job = command.Job,
            StartedAt = command.StartedAt,
            FinishedAt = now,
            Outcome = command.Result.Outcome,
            Counters = JsonSerializer.Serialize(command.Result.Counters),
            Error = command.Result.Error is { } error && error.Length > JobRunRules.ErrorLength ? error[..JobRunRules.ErrorLength] : command.Result.Error,
        });
        await dbContext.SaveChangesAsync(ct);
        var cutoff = now - JobRunRules.Retention;
        await dbContext.JobRuns.Where(r => r.Job == command.Job && r.StartedAt < cutoff).ExecuteDeleteAsync(ct);
        return Unit.Value;
    }
}
