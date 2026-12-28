namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

internal sealed class TrackingHttpContent : HttpContent
{
    public bool IsRead { get; private set; }

    public bool IsDisposed { get; private set; }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        IsRead = true;
        return Task.CompletedTask;
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }

    protected override void Dispose(bool disposing)
    {
        IsDisposed = true;
        base.Dispose(disposing);
    }
}
