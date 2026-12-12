using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Tauchplaetze.Core.CrossCutting.Storage;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>
/// Die Bilder für Instagram im öffentlichen Container <c>social</c> (`infrastructure.md`). Instagram lädt das Bild über die URL.
/// Nach <see cref="KeepFor"/> löscht der Job die alten Bilder. Die Screenshots der CI unter <c>news/</c> bleiben (Story 010).
/// </summary>
internal class SocialImageStore(BlobServiceClient blobs) : ISocialImageStore
{
    public const string Container = "social";

    public const string ScreenshotFolder = "news/";

    private static readonly TimeSpan KeepFor = TimeSpan.FromDays(14);

    public async Task<Uri> Save(DateOnly date, SocialPostKind kind, string? subject, byte[] jpeg, CancellationToken ct)
    {
        var container = await BlobContainers.Ensure(blobs.GetBlobContainerClient(Container), ct, PublicAccessType.Blob);
        var blob = container.GetBlobClient($"{date:yyyy-MM-dd}-{kind.ToString().ToLowerInvariant()}{(subject is null ? "" : "-" + subject.Replace(':', '-'))}.jpg");
        await blob.UploadAsync(new BinaryData(jpeg), new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = "image/jpeg" } }, ct);
        return blob.Uri;
    }

    public async Task<byte[]?> LoadScreenshot(string newsId, CancellationToken ct)
    {
        var blob = blobs.GetBlobContainerClient(Container).GetBlobClient($"{ScreenshotFolder}{newsId}.png");
        try
        {
            var content = await blob.DownloadContentAsync(ct);
            return content.Value.Content.ToArray();
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteOlderThan(DateTimeOffset now, CancellationToken ct)
    {
        var container = await BlobContainers.Ensure(blobs.GetBlobContainerClient(Container), ct, PublicAccessType.Blob);
        await foreach (var item in container.GetBlobsAsync(cancellationToken: ct))
        {
            if (!item.Name.StartsWith(ScreenshotFolder, StringComparison.Ordinal) && item.Properties.LastModified < now - KeepFor)
            {
                await container.DeleteBlobIfExistsAsync(item.Name, cancellationToken: ct);
            }
        }
    }
}

/// <summary>Speicher der Bilder für Instagram mit öffentlicher URL.</summary>
internal interface ISocialImageStore
{
    /// <summary>Speichert das Bild eines Tages und gibt seine öffentliche URL zurück. Ein zweiter Aufruf überschreibt es.</summary>
    Task<Uri> Save(DateOnly date, SocialPostKind kind, string? subject, byte[] jpeg, CancellationToken ct);

    /// <summary>Der Screenshot, den die CI für eine Neuigkeit abgelegt hat. <c>null</c>, wenn es keinen gibt.</summary>
    Task<byte[]?> LoadScreenshot(string newsId, CancellationToken ct);

    /// <summary>Löscht Bilder, die Instagram längst geladen hat.</summary>
    Task DeleteOlderThan(DateTimeOffset now, CancellationToken ct);
}
