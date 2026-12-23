using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.CrossCutting.UseCases;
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

    /// <summary>Zähler nur für den Teil, der lief: Ein gesperrter Import der Einträge oder ein Tag ohne Abgleich der Stationen ergäbe sonst Nullen.</summary>
    internal static JobResult Outcome(ImportSusvEntriesResult entries, ImportSusvFillingStationsResult stations)
    {
        var stationsRan = !stations.NotDue && !stations.Locked;
        if (entries.Locked && !stationsRan)
        {
            return JobResult.Skipped();
        }

        var counters = new List<(string, int)>();
        if (!entries.Locked)
        {
            counters.AddRange([("entries", entries.Entries), ("new", entries.New), ("changed", entries.Changed), ("removed", entries.Removed), ("failedTopics", entries.FailedTopics)]);
        }

        var missingCultures = stations.MissingCultures?.Count ?? 0;
        if (stationsRan && !stations.Failed)
        {
            counters.AddRange([("stations", stations.Stations), ("newStations", stations.New), ("removedStations", stations.Removed), ("missingCultures", missingCultures)]);
        }

        var failed = entries.FailedTopics > 0 || stations.Failed || missingCultures > 0;
        return failed ? JobResult.Partial([.. counters]) : JobResult.Done([.. counters]);
    }
}
