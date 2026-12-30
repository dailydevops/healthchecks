namespace NetEvolve.HealthChecks.Tests.Unit.Http;

using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Http;

[TestGroup(nameof(Http))]
public sealed class HttpClientLifetimeTests
{
    private const int Probes = 5;

    [Test]
    public async Task CheckHealthAsync_WhenClientIsTransient_ShouldDisposeClientWithEachProbe(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new OkHandler();
        var factory = new TrackingHttpClientFactory(handler);

        // Act & Assert
        await RunProbesAsync(
            services => services.AddSingleton<IHttpClientFactory>(factory),
            keyedService: null,
            () => factory.Disposed,
            expectedDisposed: Probes,
            cancellationToken
        );
    }

    [Test]
    public async Task CheckHealthAsync_WhenKeyedClientIsTransient_ShouldDisposeClientWithEachProbe(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new OkHandler();
        var factory = new TrackingHttpClientFactory(handler);

        // Act & Assert
        await RunProbesAsync(
            services => services.AddKeyedTransient("key", (_, _) => factory.CreateClient(string.Empty)),
            "key",
            () => factory.Disposed,
            expectedDisposed: Probes,
            cancellationToken
        );
    }

    [Test]
    public async Task CheckHealthAsync_WhenClientIsSingleton_ShouldNotDisposeClient(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new OkHandler();
        var factory = new TrackingHttpClientFactory(handler);

        // Act & Assert
        await RunProbesAsync(
            services => services.AddSingleton(_ => factory.CreateClient(string.Empty)),
            keyedService: null,
            () => factory.Disposed,
            expectedDisposed: 0,
            cancellationToken
        );
    }

    private static async Task RunProbesAsync(
        Action<IServiceCollection> configureServices,
        string? keyedService,
        Func<int> disposedClients,
        int expectedDisposed,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        configureServices(services);
        _ = services
            .AddHealthChecks()
            .AddHttp("Test", options =>
            {
                options.Uri = "http://localhost/health";
                options.KeyedService = keyedService;
                options.Timeout = 10_000;
            });
        await using var provider = services.BuildServiceProvider();
        var healthCheckService = provider.GetRequiredService<HealthCheckService>();

        for (var i = 0; i < Probes; i++)
        {
            var report = await healthCheckService.CheckHealthAsync(cancellationToken);
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
        }

        _ = await Assert.That(disposedClients()).IsEqualTo(expectedDisposed);
    }

    private sealed class TrackingHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        private int _disposed;

        public int Disposed => Volatile.Read(ref _disposed);

        public HttpClient CreateClient(string name) =>
            new TrackingHttpClient(handler, () => _ = Interlocked.Increment(ref _disposed));
    }

    private sealed class TrackingHttpClient(HttpMessageHandler handler, Action onDispose)
        : HttpClient(handler, disposeHandler: false)
    {
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                onDispose();
            }

            base.Dispose(disposing);
        }
    }

    private sealed class OkHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }
}
