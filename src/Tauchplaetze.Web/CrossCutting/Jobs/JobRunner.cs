using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.Features.Jobs.Commands;

namespace Tauchplaetze.Web.CrossCutting.Jobs;

/// <summary>
/// Führt einen Lauf in einem eigenen Scope aus und meldet Start und Ende an den Core (`cms.md`, «Jobs»). Enthält keine Fachlogik (ADR-006).
/// Eine Exception des Laufs geht nach dem Melden an den Worker zurück, damit sein Log gleich bleibt (Alerts suchen diese Texte).
/// </summary>
internal sealed class JobRunner(IServiceScopeFactory scopes, TimeProvider time, ILogger<JobRunner> logger)
{
    public async Task Run(JobName job, Func<IServiceProvider, CancellationToken, Task<JobResult>> work, CancellationToken ct)
    {
        var startedAt = await Begin(job, ct);

        JobResult result;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            result = await work(scope.ServiceProvider, ct);
        }
        catch (Exception ex)
        {
            await End(job, startedAt, ct.IsCancellationRequested ? JobResult.Idle : JobResult.Failed(ex.Message));
            throw;
        }

        await End(job, startedAt, result);
    }

    /// <remarks>Ein Fehler beim Melden darf den Job nicht stören. Er landet nur im Log, der Lauf zählt ab jetzt.</remarks>
    private async Task<DateTimeOffset> Begin(JobName job, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ICommandHandler<BeginJobRunCommand, DateTimeOffset>>().Handle(new BeginJobRunCommand(job), ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Start of job {Job} could not be recorded", job);
            return time.GetUtcNow();
        }
    }

    /// <remarks>Ein Fehler beim Melden darf den Job nicht stören. Er landet nur im Log.</remarks>
    private async Task End(JobName job, DateTimeOffset startedAt, JobResult result)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ICommandHandler<EndJobRunCommand, Unit>>().Handle(new EndJobRunCommand(job, startedAt, result), CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Run of job {Job} could not be recorded", job);
        }
    }
}
