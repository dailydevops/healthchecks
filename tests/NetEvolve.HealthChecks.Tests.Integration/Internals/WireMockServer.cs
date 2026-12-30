namespace NetEvolve.HealthChecks.Tests.Integration.Internals;

using System;
using System.Net.Http;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

/// <summary>Simulates a cloud service, which has no emulator, with predefined responses.</summary>
public abstract class WireMockServer : IAsyncInitializer, IAsyncDisposable
{
    private const int HttpPort = 8080;
    private const int HttpsPort = 8443;

    private readonly IContainer _container;

    protected WireMockServer(string mappings)
    {
        _container = new ContainerBuilder(
            /*dockerimage*/"wiremock/wiremock:3.13.3"
        )
            .WithPortBinding(HttpPort, true)
            .WithPortBinding(HttpsPort, true)
            .WithCommand("--https-port", $"{HttpsPort}")
            .WithResourceMapping(Encoding.UTF8.GetBytes(mappings), FilePath.Of("/home/wiremock/mappings/mappings.json"))
            .WithWaitStrategy(
                Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(x => x.ForPort(HttpPort).ForPath("/__admin/health"))
            )
            .WithLogger(NullLogger.Instance)
            .Build();

        // The clients keep the original address of the service, only the connection leads to the container.
        Handler = new SocketsHttpHandler
        {
            UseProxy = false,
            ConnectCallback = async (_, cancellationToken) =>
            {
                var client = new TcpClient();
                await client
                    .ConnectAsync(_container.Hostname, _container.GetMappedPublicPort(HttpsPort), cancellationToken)
                    .ConfigureAwait(false);
                return client.GetStream();
            },
            SslOptions = new SslClientAuthenticationOptions
            {
#pragma warning disable CA5359, S4830 // The container uses a self-signed certificate
                RemoteCertificateValidationCallback = (_, _, _, _) => true,
#pragma warning restore CA5359, S4830
            },
        };
        HttpClient = new HttpClient(Handler, disposeHandler: false);
    }

    protected SocketsHttpHandler Handler { get; }

    protected HttpClient HttpClient { get; }

    public async ValueTask DisposeAsync()
    {
        HttpClient.Dispose();
        Handler.Dispose();
        await _container.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    public async Task InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);
}
