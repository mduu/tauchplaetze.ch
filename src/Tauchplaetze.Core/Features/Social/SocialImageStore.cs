using System.Text.RegularExpressions;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Mail;
using Tauchplaetze.Core.CrossCutting.Storage;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>
/// Die Bilder für Instagram im privaten Container <c>social</c> (`infrastructure.md`). Instagram lädt das Bild über die Website (<see cref="SocialImageFiles.PublicPath"/>).
/// Nach <see cref="KeepFor"/> löscht der Job die alten Bilder. Die Screenshots der CI unter <c>news/</c> bleiben (Story 010).
/// </summary>
internal class SocialImageStore(BlobServiceClient blobs, IOptions<PublicSiteOptions> site) : ISocialImageStore
{
    public const string Container = "social";

    public const string ScreenshotFolder = "news/";

    private static readonly TimeSpan KeepFor = TimeSpan.FromDays(14);

    public async Task<Uri> Save(DateOnly date, SocialPostKind kind, string? subject, byte[] jpeg, CancellationToken ct)
    {
        var container = await BlobContainers.Ensure(blobs.GetBlobContainerClient(Container), ct);
        var name = SocialImageFiles.Name(date, kind, subject);
        await container.GetBlobClient(name).UploadAsync(new BinaryData(jpeg), new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = "image/jpeg" } }, ct);
        return new Uri(site.Value.Link($"{SocialImageFiles.PublicPath}/{name}"));
    }

    public Task<byte[]?> Load(string file, CancellationToken ct) => Download(file, ct);

    public Task<byte[]?> LoadScreenshot(string newsId, CancellationToken ct) => Download($"{ScreenshotFolder}{newsId}.png", ct);

    public async Task DeleteOlderThan(DateTimeOffset now, CancellationToken ct)
    {
        var container = await BlobContainers.Ensure(blobs.GetBlobContainerClient(Container), ct);
        await foreach (var item in container.GetBlobsAsync(cancellationToken: ct))
        {
            if (!item.Name.StartsWith(ScreenshotFolder, StringComparison.Ordinal) && item.Properties.LastModified < now - KeepFor)
            {
                await container.DeleteBlobIfExistsAsync(item.Name, cancellationToken: ct);
            }
        }
    }

    private async Task<byte[]?> Download(string name, CancellationToken ct)
    {
        try
        {
            return (await blobs.GetBlobContainerClient(Container).GetBlobClient(name).DownloadContentAsync(ct)).Value.Content.ToArray();
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }
}

/// <summary>Name eines Bildes für Instagram: Tag, Art und, wenn es mehrere am Tag geben kann, der Bezug.</summary>
public static partial class SocialImageFiles
{
    /// <summary>Pfad, unter dem die App die Bilder ausliefert: `/social/{datei}`.</summary>
    public const string PublicPath = "/social";

    /// <summary>Jedes Zeichen des Bezugs ausserhalb von <c>A-Z a-z 0-9 _ -</c> wird zu <c>-</c>. So ist jeder Name auch abrufbar (<see cref="IsValidName"/>).</summary>
    public static string Name(DateOnly date, SocialPostKind kind, string? subject)
    {
        var suffix = subject is null ? "" : "-" + Truncate(Forbidden().Replace(subject, "-"), MaxSubject);
        return $"{date:yyyy-MM-dd}-{kind.ToString().ToLowerInvariant()}{suffix}.jpg";
    }

    /// <summary>Nur Namen in der Form von <see cref="Name"/>. So bleiben die Screenshots unter <c>news/</c> und fremde Pfade unerreichbar.</summary>
    public static bool IsValidName(string file) => NamePattern().IsMatch(file);

    private const int MaxSubject = 100;

    private static string Truncate(string text, int length) => text.Length <= length ? text : text[..length];

    [GeneratedRegex("[^A-Za-z0-9_-]")]
    private static partial Regex Forbidden();

    [GeneratedRegex("^[0-9]{4}-[0-9]{2}-[0-9]{2}-[A-Za-z0-9_-]{1,120}\\.jpg$")]
    private static partial Regex NamePattern();
}

/// <summary>Speicher der Bilder für Instagram.</summary>
internal interface ISocialImageStore
{
    /// <summary>Speichert das Bild eines Tages und gibt seine öffentliche URL auf der Website zurück. Ein zweiter Aufruf überschreibt es.</summary>
    Task<Uri> Save(DateOnly date, SocialPostKind kind, string? subject, byte[] jpeg, CancellationToken ct);

    /// <summary>Ein gespeichertes Bild nach seinem Namen. <c>null</c>, wenn es keines gibt.</summary>
    Task<byte[]?> Load(string file, CancellationToken ct);

    /// <summary>Der Screenshot, den die CI für eine Neuigkeit abgelegt hat. <c>null</c>, wenn es keinen gibt.</summary>
    Task<byte[]?> LoadScreenshot(string newsId, CancellationToken ct);

    /// <summary>Löscht Bilder, die Instagram längst geladen hat.</summary>
    Task DeleteOlderThan(DateTimeOffset now, CancellationToken ct);
}
