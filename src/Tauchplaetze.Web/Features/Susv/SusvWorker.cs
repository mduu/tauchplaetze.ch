using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.FillingStations.Commands;
using Tauchplaetze.Core.Features.Susv.Commands;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Susv;

/// <summary>
/// Startet täglich zur Zeit aus <see cref="JobSchedules.Susv"/> die Commands `ImportSusvEntries` und `ImportSusvFillingStations`.
/// Ob der Abgleich der Füllstationen fällig ist, entscheidet der Command. Enthält keine Fachlogik (ADR-006).
/// </summary>
internal class SusvWorker(JobRunner runner, TimeProvider time, ILogger<SusvWorker> logger)
    : DailyWorker(JobName.Susv, [JobSchedules.Susv], runner, time, logger)
{
    protected override async Task<JobResult> Run(IServiceProvider services, CancellationToken ct)
    {
        var result = await services.GetRequiredService<ICommandHandler<ImportSusvEntriesCommand, ImportSusvEntriesResult>>()
            .Handle(new ImportSusvEntriesCommand(), ct);
        logger.LogInformation("SUSV import: {Entries} entries, {New} new, {Changed} changed, {Removed} removed, {FailedTopics} topics failed, locked {Locked}",
            result.Entries, result.New, result.Changed, result.Removed, result.FailedTopics, result.Locked);
        var stations = await services.GetRequiredService<ICommandHandler<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>>()
            .Handle(new ImportSusvFillingStationsCommand(), ct);
        logger.LogInformation("SUSV filling stations: {Stations} stations, {New} new, {Removed} removed, failed {Failed}, not due {NotDue}, locked {Locked}",
            stations.Stations, stations.New, stations.Removed, stations.Failed, stations.NotDue, stations.Locked);
        var counters = new[]
        {
            ("entries", result.Entries), ("new", result.New), ("changed", result.Changed), ("removed", result.Removed), ("failedTopics", result.FailedTopics),
            ("stations", stations.Stations), ("newStations", stations.New), ("removedStations", stations.Removed),
        };
        var failed = result.FailedTopics > 0 || stations.Failed;
        return result.Locked ? JobResult.Skipped() : failed ? JobResult.Partial(counters) : JobResult.Done(counters);
    }
}
