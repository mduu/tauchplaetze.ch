using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Jobs.Queries;

/// <summary>Die letzten <see cref="Count"/> Läufe eines Jobs mit Arbeit, neueste zuerst. Nur Admins, sonst <c>null</c>.</summary>
public record GetJobRunsQuery(string AdminId, JobName Job, int Count = 20);

internal class GetJobRunsHandler(TauchplaetzeDbContext dbContext, AccountRoles roles) : IQueryHandler<GetJobRunsQuery, IReadOnlyList<JobRunEntry>?>
{
    public async Task<IReadOnlyList<JobRunEntry>?> Handle(GetJobRunsQuery query, CancellationToken ct = default)
    {
        if (!(await roles.Of(query.AdminId)).CanAdminister)
        {
            return null;
        }

        var runs = await dbContext.JobRuns.AsNoTracking()
            .Where(r => r.Job == query.Job)
            .OrderByDescending(r => r.StartedAt)
            .Take(query.Count)
            .ToListAsync(ct);
        return [.. runs.Select(GetJobsHandler.Entry)];
    }
}
