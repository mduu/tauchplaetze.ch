using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.CrossCutting.Caching;

/// <summary>Daten-Cache der öffentlichen Seiten (`architecture.md`, «Daten-Cache»).</summary>
/// <remarks>
/// Lädt in einem eigenen Scope: Layout und Seite rendern gleichzeitig und teilen sich keinen <see cref="TauchplaetzeDbContext"/>.
/// Alle Anfragen teilen dieselben Objekte: nur lesen, nie ändern.
/// </remarks>
internal sealed class PublicDataCache(IMemoryCache memory, IServiceScopeFactory scopes, TimeProvider time, IOptions<PublicCacheOptions> options) : IPublicCache
{
    private readonly ConcurrentDictionary<string, CancellationTokenSource> tags = new();

    private readonly Lock gate = new();

    public async Task<T> Get<T>(string key, IReadOnlyList<string> tagNames, Func<TauchplaetzeDbContext, DateOnly, CancellationToken, Task<T>> load, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var today = SwissTime.DayOf(now);
        if (options.Value.Minutes <= 0)
        {
            return await Load(load, today, ct);
        }

        var entryKey = $"public-data:{key}:{today:yyyy-MM-dd}";
        return await Entry(entryKey, now, tagNames, () => Load(load, today, CancellationToken.None)).WaitAsync(ct);
    }

    /// <remarks>Die Quelle des Tokens bleibt ohne Dispose: Ein Eintrag, der gerade entsteht, kann ihr Token noch holen.</remarks>
    public Task Evict(string tag, CancellationToken ct)
    {
        if (tags.TryRemove(tag, out var source))
        {
            source.Cancel();
        }

        return Task.CompletedTask;
    }

    private Task<T> Entry<T>(string entryKey, DateTimeOffset now, IReadOnlyList<string> tagNames, Func<Task<T>> load)
    {
        Lazy<Task<T>>? cached;
        var created = false;
        lock (gate)
        {
            if (!memory.TryGetValue(entryKey, out cached) || cached is null)
            {
                cached = new Lazy<Task<T>>(load);
                memory.Set(entryKey, cached, Options(now, tagNames));
                created = true;
            }
        }

        var entry = cached;
        if (created)
        {
            _ = entry.Value.ContinueWith(_ => Forget(entryKey, entry), CancellationToken.None,
                TaskContinuationOptions.NotOnRanToCompletion | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }

        return entry.Value;
    }

    private async Task<T> Load<T>(Func<TauchplaetzeDbContext, DateOnly, CancellationToken, Task<T>> load, DateOnly today, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await load(scope.ServiceProvider.GetRequiredService<TauchplaetzeDbContext>(), today, ct);
    }

    private MemoryCacheEntryOptions Options(DateTimeOffset now, IReadOnlyList<string> tagNames)
    {
        var entryOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = PublicCacheOptions.Lifetime(now, TimeSpan.FromMinutes(options.Value.Minutes)),
        };
        foreach (var tag in tagNames.Append(PublicCacheTags.All).Distinct())
        {
            entryOptions.AddExpirationToken(new CancellationChangeToken(tags.GetOrAdd(tag, _ => new CancellationTokenSource()).Token));
        }

        return entryOptions;
    }

    private void Forget<T>(string entryKey, Lazy<Task<T>> entry)
    {
        lock (gate)
        {
            if (memory.TryGetValue(entryKey, out Lazy<Task<T>>? cached) && ReferenceEquals(cached, entry))
            {
                memory.Remove(entryKey);
            }
        }
    }
}
