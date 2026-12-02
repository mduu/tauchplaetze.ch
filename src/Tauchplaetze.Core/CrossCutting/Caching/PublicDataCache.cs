using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.CrossCutting.Caching;

/// <summary>
/// Daten-Cache der öffentlichen Seiten im Speicher der App (`architecture.md`, «Caching», «Daten-Cache»).
/// Der Key hängt an der Quelle (Station, SUSV), nicht an Platz oder Sprache. Ein Eintrag gilt so lange wie eine Seite im Output Cache
/// und nur am Kalendertag (Schweizer Zeit), an dem er entstand.
/// </summary>
/// <remarks>
/// Laden mehrere Anfragen denselben Eintrag, fragt nur eine die Datenbank. Sie lädt in einem eigenen Scope:
/// Layout und Seite rendern gleichzeitig und teilen sich keinen <see cref="TauchplaetzeDbContext"/>.
/// Ein Tag, der während des Ladens geleert wird, lässt den Eintrag sofort verfallen.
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
        Lazy<Task<T>> entry;
        lock (gate)
        {
            if (!memory.TryGetValue(entryKey, out Lazy<Task<T>>? cached) || cached is null)
            {
                cached = new Lazy<Task<T>>(() => Load(load, today, CancellationToken.None));
                memory.Set(entryKey, cached, Options(now, tagNames));
            }

            entry = cached;
        }

        try
        {
            return await entry.Value.WaitAsync(ct);
        }
        catch (Exception) when (entry.Value.IsFaulted)
        {
            Forget(entryKey, entry);
            throw;
        }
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
