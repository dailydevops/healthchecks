namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

/// <summary>
/// Starts an HTTP server on a free loopback port.
/// </summary>
internal static class LocalHttpServer
{
    public static async Task<WebApplication> StartAsync(RequestDelegate handler, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.Logging.ClearProviders();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");

        var server = builder.Build();
        server.Run(handler);
        await server.StartAsync(cancellationToken);

        return server;
    }

    public static string GetAddress(this WebApplication server) => server.Urls.First();
}
