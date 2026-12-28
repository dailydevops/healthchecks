namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

internal sealed class StubHttpMessageHandler(HttpStatusCode statusCode, HttpContent content) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    ) => Task.FromResult(new HttpResponseMessage(statusCode) { Content = content });
}
