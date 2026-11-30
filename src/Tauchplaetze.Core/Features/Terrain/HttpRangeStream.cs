using System.Net.Http.Headers;

namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>
/// Eine Datei auf einem Server als lesbarer Stream mit Seek, geladen in Blöcken über HTTP Range.
/// So liest <see cref="System.IO.Compression.ZipArchive"/> aus einem ZIP von mehreren 100 MB nur das Verzeichnis und die nötigen Einträge.
/// </summary>
internal sealed class HttpRangeStream : Stream
{
    private const int BlockSize = 1 << 20;

    private readonly HttpClient http;
    private readonly Uri uri;
    private readonly Dictionary<long, byte[]> blocks = [];
    private long position;

    private HttpRangeStream(HttpClient http, Uri uri, long length)
    {
        this.http = http;
        this.uri = uri;
        Length = length;
    }

    /// <summary>Anzahl Requests für Blöcke, für das Log.</summary>
    public int Requests { get; private set; }

    public static async Task<HttpRangeStream> Open(HttpClient http, Uri uri, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Range = new RangeHeaderValue(0, 0);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode != System.Net.HttpStatusCode.PartialContent)
        {
            throw new InvalidOperationException($"{uri}: {(int)response.StatusCode} instead of 206, no HTTP range support.");
        }

        var length = response.Content.Headers.ContentRange?.Length
            ?? throw new InvalidOperationException($"{uri}: no Content-Range in the response.");
        return new HttpRangeStream(http, uri, length);
    }

    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => false;

    public override long Length { get; }

    public override long Position
    {
        get => position;
        set => position = Math.Clamp(value, 0, Length);
    }

    /// <remarks>Nur als Rückfall. Der Job liest asynchron.</remarks>
    public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
    {
        var total = 0;
        while (total < buffer.Length && position < Length)
        {
            var index = position / BlockSize;
            var block = await Block(index, ct);
            var within = (int)(position - index * BlockSize);
            var take = Math.Min(buffer.Length - total, block.Length - within);
            block.AsMemory(within, take).CopyTo(buffer[total..]);
            total += take;
            position += take;
        }

        return total;
    }

    public override long Seek(long offset, SeekOrigin origin) => Position = origin switch
    {
        SeekOrigin.Begin => offset,
        SeekOrigin.Current => position + offset,
        _ => Length + offset,
    };

    public override void Flush()
    {
    }

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    private async Task<byte[]> Block(long index, CancellationToken ct)
    {
        if (blocks.TryGetValue(index, out var cached))
        {
            return cached;
        }

        var from = index * BlockSize;
        var to = Math.Min(Length, from + BlockSize) - 1;
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Range = new RangeHeaderValue(from, to);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode != System.Net.HttpStatusCode.PartialContent)
        {
            throw new InvalidOperationException($"{uri}: {(int)response.StatusCode} instead of 206 for range from {from}.");
        }

        var data = await response.Content.ReadAsByteArrayAsync(ct);
        if (data.Length != to - from + 1)
        {
            throw new InvalidOperationException($"{uri}: {data.Length} instead of {to - from + 1} bytes from {from}.");
        }

        Requests++;
        blocks[index] = data;
        return data;
    }
}
