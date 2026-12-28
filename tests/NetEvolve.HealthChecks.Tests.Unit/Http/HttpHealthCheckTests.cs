namespace NetEvolve.HealthChecks.Tests.Unit.Http;

using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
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
}
