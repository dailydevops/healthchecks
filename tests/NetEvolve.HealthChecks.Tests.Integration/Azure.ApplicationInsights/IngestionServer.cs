namespace NetEvolve.HealthChecks.Tests.Integration.Azure.ApplicationInsights;

using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetEvolve.HealthChecks.Azure.ApplicationInsights;
using TUnit.Core.Interfaces;

/// <summary>Local replacement for the ingestion endpoint, which has no emulator. It knows a single instrumentation key.</summary>
public sealed class IngestionServer : IAsyncInitializer, IAsyncDisposable
{
    public const string InstrumentationKey = "12345678-1234-1234-1234-123456789abc";

    private readonly WebApplication _server;

    public IngestionServer()
    {
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.Logging.ClearProviders();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");

        _server = builder.Build();
        _ = _server.MapPost("/v2.1/track", TrackAsync);
    }

    public string Endpoint => $"{_server.Urls.First()}/";

    public string ConnectionString => $"InstrumentationKey={InstrumentationKey};IngestionEndpoint={Endpoint}";

    /// <summary>Sends the requests of the health check to this server, even if they address the default endpoint.</summary>
    public void Intercept(IServiceCollection services) =>
        _ = services
            .AddHttpClient(ApplicationInsightsAvailabilityHealthCheck.HttpClientName)
            .AddHttpMessageHandler(() => new RerouteHandler(new Uri(Endpoint)));

    public async Task InitializeAsync() => await _server.StartAsync().ConfigureAwait(false);

    public async ValueTask DisposeAsync() => await _server.DisposeAsync().ConfigureAwait(false);

    private static async Task TrackAsync(HttpContext context)
    {
        using var reader = new StreamReader(context.Request.Body);
        using var telemetry = JsonDocument.Parse(await reader.ReadToEndAsync(context.RequestAborted));
        var isKnown = telemetry.RootElement.GetProperty("iKey").GetString() == InstrumentationKey;

        context.Response.StatusCode = isKnown ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest;
        await context.Response.WriteAsync(
            isKnown
                ? """{"itemsReceived":1,"itemsAccepted":1,"errors":[]}"""
                : """{"itemsReceived":1,"itemsAccepted":0,"errors":[{"index":0,"statusCode":400,"message":"Invalid instrumentation key"}]}""",
            context.RequestAborted
        );
    }

    private sealed class RerouteHandler(Uri server) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            request.RequestUri = new Uri(server, request.RequestUri!.PathAndQuery);
            return base.SendAsync(request, cancellationToken);
        }
    }
}
