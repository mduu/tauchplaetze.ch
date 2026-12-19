using System.Collections.Concurrent;
using Tauchplaetze.Core.Features.Social;

namespace Tauchplaetze.Core.Tests.Sql;

/// <summary>Bilder für Instagram im Speicher statt in Blob Storage.</summary>
internal class InMemorySocialImageStore : ISocialImageStore
{
    public ConcurrentDictionary<string, byte[]> Saved { get; } = new();

    public Task<Uri> Save(DateOnly date, SocialPostKind kind, string? subject, byte[] jpeg, CancellationToken ct)
    {
        var name = $"{date:yyyy-MM-dd}-{kind}{(subject is null ? "" : "-" + subject)}.jpg";
        Saved[name] = jpeg;
        return Task.FromResult(new Uri($"https://social.test/{name}"));
    }

    public Task<byte[]?> Load(string file, CancellationToken ct) => Task.FromResult(Saved.GetValueOrDefault(file));

    public ConcurrentDictionary<string, byte[]> Screenshots { get; } = new();

    public Task<byte[]?> LoadScreenshot(string newsId, CancellationToken ct) => Task.FromResult(Screenshots.GetValueOrDefault(newsId));

    public Task DeleteOlderThan(DateTimeOffset now, CancellationToken ct) => Task.CompletedTask;
}
