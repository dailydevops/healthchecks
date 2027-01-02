namespace NetEvolve.HealthChecks.Tests.Integration.Grpc;

using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using global::Grpc.Health.V1;
using global::Grpc.HealthCheck;
using global::Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

/// <summary>
/// gRPC servers in the test process. They listen on the loopback address with HTTP/2 and without TLS.
/// </summary>
public sealed class GrpcServer : IAsyncInitializer, IAsyncDisposable
{
    internal const string ServingService = "test.Serving";
    internal const string NotServingService = "test.NotServing";

    private WebApplication _server = default!;
    private WebApplication _serverWithoutHealthService = default!;
    private GrpcChannel _channel = default!;

    /// <summary>The address of a server with the health service.</summary>
    public Uri Address { get; private set; } = default!;

    /// <summary>The address of a server that does not implement the health checking protocol.</summary>
    public Uri AddressWithoutHealthService { get; private set; } = default!;

    public Health.HealthClient CreateClient() => new(_channel);

    public async Task InitializeAsync()
    {
        var health = new HealthServiceImpl();
        health.SetStatus(string.Empty, HealthCheckResponse.Types.ServingStatus.Serving);
        health.SetStatus(ServingService, HealthCheckResponse.Types.ServingStatus.Serving);
        health.SetStatus(NotServingService, HealthCheckResponse.Types.ServingStatus.NotServing);

        _server = Create(health);
        _ = _server.MapGrpcService<HealthServiceImpl>();
        await _server.StartAsync().ConfigureAwait(false);
        Address = new Uri(_server.Urls.First());

        _serverWithoutHealthService = Create(health);
        await _serverWithoutHealthService.StartAsync().ConfigureAwait(false);
        AddressWithoutHealthService = new Uri(_serverWithoutHealthService.Urls.First());

        _channel = GrpcChannel.ForAddress(Address);
    }

    public async ValueTask DisposeAsync()
    {
        _channel?.Dispose();

        if (_server is not null)
        {
            await _server.DisposeAsync().ConfigureAwait(false);
        }

        if (_serverWithoutHealthService is not null)
        {
            await _serverWithoutHealthService.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static WebApplication Create(HealthServiceImpl health)
    {
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.Logging.ClearProviders();
        _ = builder.WebHost.ConfigureKestrel(options =>
            options.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = HttpProtocols.Http2)
        );
        _ = builder.Services.AddGrpc();
        _ = builder.Services.AddSingleton(health);
        return builder.Build();
    }
}
