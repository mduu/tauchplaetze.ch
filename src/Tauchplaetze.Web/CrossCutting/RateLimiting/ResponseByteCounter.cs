using System.IO.Pipelines;
using Microsoft.AspNetCore.Http.Features;

namespace Tauchplaetze.Web.CrossCutting.RateLimiting;

/// <summary>Zählt die Bytes, die eine Antwort an den Server übergibt: über den Stream, den Writer oder als Datei. Ändert nichts an der Antwort.</summary>
internal sealed class ResponseByteCounter : IHttpResponseBodyFeature
{
    private readonly IHttpResponseBodyFeature inner;

    private long sent;

    public ResponseByteCounter(IHttpResponseBodyFeature inner)
    {
        this.inner = inner;
        Stream = new CountingStream(inner.Stream, Add);
        Writer = new CountingWriter(inner.Writer, Add);
    }

    public long Sent => Interlocked.Read(ref sent);

    public Stream Stream { get; }

    public PipeWriter Writer { get; }

    public void DisableBuffering() => inner.DisableBuffering();

    public Task StartAsync(CancellationToken cancellationToken = default) => inner.StartAsync(cancellationToken);

    public Task CompleteAsync() => inner.CompleteAsync();

    public Task SendFileAsync(string path, long offset, long? count, CancellationToken cancellationToken = default)
    {
        Add(count ?? new FileInfo(path).Length - offset);
        return inner.SendFileAsync(path, offset, count, cancellationToken);
    }

    private void Add(long bytes) => Interlocked.Add(ref sent, bytes);

    private sealed class CountingStream(Stream inner, Action<long> add) : Stream
    {
        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => inner.CanWrite;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() => inner.Flush();

        public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
        {
            add(count);
            inner.Write(buffer, offset, count);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            add(buffer.Length);
            return inner.WriteAsync(buffer, cancellationToken);
        }
    }

    private sealed class CountingWriter(PipeWriter inner, Action<long> add) : PipeWriter
    {
        public override bool CanGetUnflushedBytes => inner.CanGetUnflushedBytes;

        public override long UnflushedBytes => inner.UnflushedBytes;

        public override void Advance(int bytes)
        {
            add(bytes);
            inner.Advance(bytes);
        }

        public override void CancelPendingFlush() => inner.CancelPendingFlush();

        public override void Complete(Exception? exception = null) => inner.Complete(exception);

        public override ValueTask CompleteAsync(Exception? exception = null) => inner.CompleteAsync(exception);

        public override ValueTask<FlushResult> FlushAsync(CancellationToken cancellationToken = default) => inner.FlushAsync(cancellationToken);

        public override Memory<byte> GetMemory(int sizeHint = 0) => inner.GetMemory(sizeHint);

        public override Span<byte> GetSpan(int sizeHint = 0) => inner.GetSpan(sizeHint);

        public override ValueTask<FlushResult> WriteAsync(ReadOnlyMemory<byte> source, CancellationToken cancellationToken = default)
        {
            add(source.Length);
            return inner.WriteAsync(source, cancellationToken);
        }
    }
}
