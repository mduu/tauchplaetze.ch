using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.FillingStations.Commands;
using Tauchplaetze.Core.Features.Susv.Commands;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Susv;

/// <summary>
/// Startet täglich zur Zeit aus <see cref="JobSchedules.Susv"/> den Command `SyncSusv` (Einträge und Füllstationen).
/// Ob der Abgleich der Füllstationen fällig ist, entscheidet der Command. Enthält keine Fachlogik (ADR-006).
/// </summary>
internal class SusvWorker(JobRunner runner, TimeProvider time, ILogger<SusvWorker> logger)
    : DailyWorker(JobName.Susv, [JobSchedules.Susv], runner, time, logger)
{
    protected override async Task<JobResult> Run(IServiceProvider services, CancellationToken ct)
    {
        var result = await services.GetRequiredService<ICommandHandler<SyncSusvCommand, SyncSusvResult>>().Handle(new SyncSusvCommand(), ct);
        return Outcome(result.Entries, result.Stations);
    }

    /// <summary>Die Zähler der Stationen nur, wenn der Abgleich der Stationen lief: An den übrigen Tagen stünden dort Nullen.</summary>
    private static JobResult Outcome(ImportSusvEntriesResult result, ImportSusvFillingStationsResult stations)
    {
        var ran = !stations.NotDue && !stations.Locked;
        var counters = new List<(string, int)>
        {
            ("entries", result.Entries), ("new", result.New), ("changed", result.Changed), ("removed", result.Removed), ("failedTopics", result.FailedTopics),
        };
        if (ran && !stations.Failed)
        {
            counters.AddRange([("stations", stations.Stations), ("newStations", stations.New), ("removedStations", stations.Removed)]);
        }

        var failed = result.FailedTopics > 0 || stations.Failed;
        return result.Locked && !ran ? JobResult.Skipped() : failed ? JobResult.Partial([.. counters]) : JobResult.Done([.. counters]);
    }
}
