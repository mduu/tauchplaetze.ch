using System.Collections.Concurrent;
using Tauchplaetze.Core.Features.Editorial;

namespace Tauchplaetze.Core.Tests.Sql;

internal sealed class InMemoryRevisionStore : IRevisionStore
{
    private readonly ConcurrentDictionary<string, byte[]> blobs = new();

    public IReadOnlyCollection<string> Paths => [.. blobs.Keys];

    /// <summary>So viele Versionen lassen sich noch speichern, danach wirft der Speicher wie bei einem Ausfall.</summary>
    public int? SavesUntilOutage { get; set; }

    public Task Save(string path, byte[] content, CancellationToken ct)
    {
        if (SavesUntilOutage == 0)
        {
            throw new IOException($"Revision store unavailable: {path}");
        }

        SavesUntilOutage--;

        blobs[path] = content;
        return Task.CompletedTask;
    }

    /// <summary>Läuft einmal beim nächsten Laden, etwa für eine zweite Person, die gleichzeitig entscheidet.</summary>
    public Func<Task>? OnNextLoad { get; set; }

    public async Task<byte[]> Load(string path, CancellationToken ct)
    {
        if (OnNextLoad is { } meanwhile)
        {
            OnNextLoad = null;
            await meanwhile();
        }

        return blobs[path];
    }

    public void Clear()
    {
        blobs.Clear();
        SavesUntilOutage = null;
        OnNextLoad = null;
    }
}
