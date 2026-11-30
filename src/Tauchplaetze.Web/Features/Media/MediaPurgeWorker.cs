using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Media.Commands;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.Media;

/// <summary>Startet täglich zur Zeit aus <see cref="JobSchedules.MediaPurge"/> (03:30 Lokalzeit) den Command `PurgeUnusedMedia`. Enthält keine Fachlogik (ADR-006).</summary>
internal class MediaPurgeWorker(JobRunner runner, TimeProvider time, ILogger<MediaPurgeWorker> logger)
    : DailyWorker(JobName.MediaPurge, JobSchedules.MediaPurge, runner, time, logger)
{
    protected override async Task<JobResult> Run(IServiceProvider services, CancellationToken ct)
    {
        var result = await services.GetRequiredService<ICommandHandler<PurgeUnusedMediaCommand, PurgeUnusedMediaResult>>()
            .Handle(new PurgeUnusedMediaCommand(), ct);
        logger.LogInformation("Media purge: {Deleted} photos deleted, skipped {Skipped}", result.Deleted, result.Skipped);
        return result.Skipped ? JobResult.Skipped() : JobResult.Done(("deleted", result.Deleted));
    }
}
