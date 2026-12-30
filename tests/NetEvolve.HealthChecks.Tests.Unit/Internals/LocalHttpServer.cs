namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Logging;

/// <summary>
/// Starts an HTTP server on a free loopback port.
/// </summary>
internal static class LocalHttpServer
{
    public static async Task<WebApplication> StartAsync(
        RequestDelegate handler,
        CancellationToken cancellationToken,
        HttpProtocols protocols = HttpProtocols.Http1AndHttp2
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.Logging.ClearProviders();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
        _ = builder.WebHost.ConfigureKestrel(options =>
            options.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = protocols)
        );

        var server = builder.Build();
        server.Run(handler);
        await server.StartAsync(cancellationToken);

        return server;
    }

    public static string GetAddress(this WebApplication server) => server.Urls.First();
}
