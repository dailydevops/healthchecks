namespace NetEvolve.HealthChecks.Tests.Unit.Http;

using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Http;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup(nameof(Http))]
public sealed class HttpHealthCheckTests
{
    [Test]
    [Arguments(HttpStatusCode.OK, HealthStatus.Healthy)]
    [Arguments(HttpStatusCode.InternalServerError, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenResponseHasBody_ShouldDisposeResponseWithoutReadingBody(
        HttpStatusCode statusCode,
        HealthStatus expectedStatus,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var content = new TrackingHttpContent();
        using var handler = new StubHttpMessageHandler(statusCode, content);
        using var httpClient = new HttpClient(handler);
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(httpClient);
        _ = services
            .AddHealthChecks()
            .AddHttp("test", options =>
            {
                options.Uri = "http://localhost/health";
                options.Timeout = Timeout.Infinite;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(expectedStatus);
            _ = await Assert.That(content.IsRead).IsFalse();
            _ = await Assert.That(content.IsDisposed).IsTrue();
        }
    }

    [Test]
    [Arguments("GET", -2)]
    [Arguments(" ", 5000)]
    public async Task CheckHealthAsync_WhenOptionsAreInvalid_ShouldReturnUnhealthyWithoutSendingRequest(
        string httpMethod,
        int timeout,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new RecordingHandler();
        using var httpClient = new HttpClient(handler);

        // Act
        var entry = await CheckAsync(
            httpClient,
            options =>
            {
                options.Uri = "http://localhost/health";
                options.HttpMethod = httpMethod;
                options.Timeout = timeout;
            },
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsTypeOf<OptionsValidationException>();
            _ = await Assert.That(handler.RequestUri).IsNull();
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenUriIsRelative_ShouldUseBaseAddressOfClient(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new RecordingHandler();
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };

        // Act
        var entry = await CheckAsync(httpClient, options => options.Uri = "health", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(handler.RequestUri).IsEqualTo(new Uri("http://localhost/health"));
        }
    }

    private static async Task<HealthReportEntry> CheckAsync(
        HttpClient httpClient,
        Action<HttpOptions> configureOptions,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(httpClient);
        _ = services.AddHealthChecks().AddHttp("test", configureOptions);
        await using var serviceProvider = services.BuildServiceProvider();

        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        return report.Entries["test"];
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestUri = request.RequestUri;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
