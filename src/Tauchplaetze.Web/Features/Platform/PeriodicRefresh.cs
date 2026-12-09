namespace Tauchplaetze.Web.Features.Platform;

/// <summary>Lädt eine interaktive Seite im Intervall neu, bis sie verschwindet. Ein Fehler beendet die Schleife nicht.</summary>
internal sealed class PeriodicRefresh(TimeSpan interval, Func<Task> refresh, ILogger logger) : IAsyncDisposable
{
    private readonly CancellationTokenSource stop = new();

    public void Start() => _ = Run();

    public async ValueTask DisposeAsync() => await stop.CancelAsync();

    private async Task Run()
    {
        using var timer = new PeriodicTimer(interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stop.Token))
            {
                await RefreshOnce();
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task RefreshOnce()
    {
        try
        {
            await refresh();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Periodic refresh failed");
        }
    }
}
