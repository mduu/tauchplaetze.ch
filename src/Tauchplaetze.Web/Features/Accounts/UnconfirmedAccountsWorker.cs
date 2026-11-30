using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Accounts;

/// <summary>Startet täglich zur Zeit aus <see cref="JobSchedules.UnconfirmedAccounts"/> (03:45 Lokalzeit) den Command `DeleteUnconfirmedAccounts`. Enthält keine Fachlogik (ADR-006).</summary>
internal class UnconfirmedAccountsWorker(JobRunner runner, TimeProvider time, ILogger<UnconfirmedAccountsWorker> logger)
    : DailyWorker(JobName.UnconfirmedAccounts, JobSchedules.UnconfirmedAccounts, runner, time, logger)
{
    protected override async Task<JobResult> Run(IServiceProvider services, CancellationToken ct)
    {
        var result = await services.GetRequiredService<ICommandHandler<DeleteUnconfirmedAccountsCommand, DeleteUnconfirmedAccountsResult>>()
            .Handle(new DeleteUnconfirmedAccountsCommand(), ct);
        logger.LogInformation("Unconfirmed accounts: {Deleted} deleted", result.Deleted);
        return JobResult.Done(("deleted", result.Deleted));
    }
}
