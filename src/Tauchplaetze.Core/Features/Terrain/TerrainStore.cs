using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Tauchplaetze.Core.CrossCutting.Storage;

namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>Ablage der Höhenraster. Die App liefert sie selbst aus (`/terrain/{datei}`), darum privat.</summary>
internal interface ITerrainStore
{
    Task Save(string file, byte[] content, CancellationToken ct);

    Task<byte[]?> Load(string file, CancellationToken ct);

    Task Delete(string file, CancellationToken ct);
}

internal class BlobTerrainStore(BlobServiceClient blobs) : ITerrainStore
{
    public const string ContainerName = "terrain";

    public async Task Save(string file, byte[] content, CancellationToken ct) =>
        await (await Container(ct)).GetBlobClient(file).UploadAsync(
            new BinaryData(content),
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = "application/octet-stream" } },
            ct);

    public async Task<byte[]?> Load(string file, CancellationToken ct)
    {
        var blob = (await Container(ct)).GetBlobClient(file);
        if (!await blob.ExistsAsync(ct))
        {
            return null;
        }

        return (await blob.DownloadContentAsync(ct)).Value.Content.ToArray();
    }

    public async Task Delete(string file, CancellationToken ct) =>
        await (await Container(ct)).DeleteBlobIfExistsAsync(file, cancellationToken: ct);

    private Task<BlobContainerClient> Container(CancellationToken ct) => BlobContainers.Ensure(blobs.GetBlobContainerClient(ContainerName), ct);
}
