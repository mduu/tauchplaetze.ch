using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Analytics.Commands;
using Tauchplaetze.Core.Features.Jobs;

namespace Tauchplaetze.Web.Features.Analytics;

/// <summary>
/// Ruft im Intervall aus <see cref="JobSchedules.UsageFlush"/> und beim Herunterfahren den Command `FlushUsage` (Story 011).
/// Läuft ohne <c>JobRunner</c>: Ein Lauf pro Minute füllte sonst die Liste der Jobs.
/// </summary>
internal sealed class UsageFlushWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<UsageFlushWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FinalFlushTimeout = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(JobSchedules.UsageFlush, time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await Flush(stoppingToken);
            }
        }
        catch (Exception) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        using var timeout = new CancellationTokenSource(FinalFlushTimeout);
        await Flush(timeout.Token);
    }

    private async Task Flush(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ICommandHandler<FlushUsageCommand, int>>().Handle(new FlushUsageCommand(), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Usage counts could not be written");
        }
    }
}
