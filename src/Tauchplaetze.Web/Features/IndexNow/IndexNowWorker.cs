using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.IndexNow;
using Tauchplaetze.Core.Features.IndexNow.Commands;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Features.IndexNow;

/// <summary>Startet den Command `SubmitIndexNow` im Intervall aus `IndexNow:Interval`. Enthält keine Fachlogik (ADR-006).</summary>
internal class IndexNowWorker(JobRunner runner, IOptions<IndexNowOptions> options, TimeProvider time, ILogger<IndexNowWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.Interval, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await Run(stoppingToken);
        }
    }

    /// <summary>Ein Fehlerstatus zählt als Fehler, auch wenn die URLs für einen Retry zurück in die Queue gingen (<c>Urls</c> = 0).</summary>
    internal static JobResult Outcome(SubmitIndexNowResult result) => result switch
    {
        { Status: { } status } when (int)status >= 300 => JobResult.Failed($"HTTP {(int)status}", ("urls", result.Urls)),
        { Urls: 0 } => JobResult.Idle,
        _ => JobResult.Done(("urls", result.Urls)),
    };

    private async Task Run(CancellationToken ct)
    {
        try
        {
            await runner.Run(JobName.IndexNow, async (services, token) =>
            {
                var result = await services.GetRequiredService<ICommandHandler<SubmitIndexNowCommand, SubmitIndexNowResult>>().Handle(new SubmitIndexNowCommand(), token);
                return Outcome(result);
            }, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "IndexNow submission failed");
        }
    }
}
