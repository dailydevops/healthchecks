namespace NetEvolve.HealthChecks.Tests.Unit.Qdrant;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Grpc.Core;
using global::Qdrant.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Qdrant;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
using TUnit.Mocks;

[TestGroup(nameof(Qdrant))]
public sealed class QdrantHealthCheckTests
{
    private const string TestName = nameof(Qdrant);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<QdrantOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new QdrantHealthCheck(serviceProvider, optionsMonitor);

        // Act
        async Task Act() => _ = await check.CheckHealthAsync(null!, default);

        // Assert
        _ = await Assert.ThrowsAsync<ArgumentNullException>("context", Act);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCancellationTokenIsCancelled_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<QdrantOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new QdrantHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };
        var cancelledToken = new CancellationToken(true);

        // Act
        var result = await check.CheckHealthAsync(context, cancelledToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Cancellation requested.");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenOptionsAreNull_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<QdrantOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new QdrantHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var result = await check.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Missing configuration.");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenConnectionIsRefused_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var endpoint = new RefusedEndpoint();
        using var client = new QdrantClient(new Uri(endpoint.Address));

        // Act
        var entry = await HealthCheckRunner.RunAsync(
            healthChecks =>
                healthChecks.AddQdrant(TestName, options => options.Timeout = 10_000).Services.AddSingleton(client),
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsTypeOf<RpcException>();
        }
    }
}
