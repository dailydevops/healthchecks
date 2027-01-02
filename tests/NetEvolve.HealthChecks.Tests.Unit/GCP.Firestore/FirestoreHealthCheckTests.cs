namespace NetEvolve.HealthChecks.Tests.Unit.GCP.Firestore;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Grpc.Core;
using Google.Cloud.Firestore;
using Google.Cloud.Firestore.V1;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.Firestore;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
using TUnit.Mocks;

[TestGroup($"GCP.{nameof(Firestore)}")]
public sealed class FirestoreHealthCheckTests
{
    private const string TestName = $"GCP.{nameof(Firestore)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<FirestoreOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new FirestoreHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<FirestoreOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new FirestoreHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<FirestoreOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new FirestoreHealthCheck(serviceProvider, optionsMonitor);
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
        var client = await new FirestoreClientBuilder
        {
            Endpoint = $"127.0.0.1:{endpoint.Port}",
            ChannelCredentials = ChannelCredentials.Insecure,
        }.BuildAsync(cancellationToken);
        var database = await FirestoreDb.CreateAsync("test-project", client);

        // Act
        var entry = await HealthCheckRunner.RunAsync(
            healthChecks =>
                healthChecks
                    .AddFirestore(TestName, options => options.Timeout = 10_000)
                    .Services.AddSingleton(database),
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
