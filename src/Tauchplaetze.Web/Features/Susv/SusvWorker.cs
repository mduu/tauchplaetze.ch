using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Susv.Commands;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Susv;

/// <summary>Startet täglich zur Zeit aus <see cref="JobSchedules.Susv"/> (04:30 Lokalzeit) den Command `ImportSusvEntries`. Enthält keine Fachlogik (ADR-006).</summary>
internal class SusvWorker(JobRunner runner, TimeProvider time, ILogger<SusvWorker> logger)
    : DailyWorker(JobName.Susv, JobSchedules.Susv, runner, time, logger)
{
    protected override async Task<JobResult> Run(IServiceProvider services, CancellationToken ct)
    {
        var result = await services.GetRequiredService<ICommandHandler<ImportSusvEntriesCommand, ImportSusvEntriesResult>>()
            .Handle(new ImportSusvEntriesCommand(), ct);
        logger.LogInformation("SUSV import: {Entries} entries, {New} new, {Changed} changed, {Removed} removed, {FailedTopics} topics failed, locked {Locked}",
            result.Entries, result.New, result.Changed, result.Removed, result.FailedTopics, result.Locked);
        var counters = new[] { ("entries", result.Entries), ("new", result.New), ("changed", result.Changed), ("removed", result.Removed), ("failedTopics", result.FailedTopics) };
        return result.Locked ? JobResult.Skipped() : result.FailedTopics > 0 ? JobResult.Done(counters) with { Outcome = JobOutcome.Partial } : JobResult.Done(counters);
    }
}
