namespace NetEvolve.HealthChecks.Tests.Unit.NATS;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::NATS.Client.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.NATS;
using TUnit.Mocks;

[TestGroup(nameof(NATS))]
public sealed class NATSHealthCheckTests
{
    private const string TestName = nameof(NATS);

    [Test]
    public async Task CheckHealthAsync_WithKeyedService_UsesKeyedService(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new NatsOptions { KeyedService = "test-key", Timeout = 10000 };

        var optionsMonitor = IOptionsMonitor<NatsOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup connection mock that returns success
        var mockConnection = INatsConnection.Mock();
        _ = mockConnection.ConnectionState.Returns(NatsConnectionState.Open);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddKeyedSingleton<INatsConnection>("test-key", mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new NatsHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        var result = await healthCheck.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Healthy");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WithoutKeyedService_UsesDefaultService(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new NatsOptions { KeyedService = null, Timeout = 1000 };

        var optionsMonitor = IOptionsMonitor<NatsOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup connection mock that returns success
        var mockConnection = INatsConnection.Mock();
        _ = mockConnection.ConnectionState.Returns(NatsConnectionState.Open);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<INatsConnection>(mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new NatsHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        var result = await healthCheck.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Healthy");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenConnectionIsLost_ReturnsUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new NatsOptions { KeyedService = null, Timeout = 1000 };

        var optionsMonitor = IOptionsMonitor<NatsOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup connection mock that returns reconnecting state
        var mockConnection = INatsConnection.Mock();
        _ = mockConnection.ConnectionState.Returns(NatsConnectionState.Reconnecting);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<INatsConnection>(mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new NatsHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        var result = await healthCheck.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That(result.Description)
                .IsEqualTo($"{TestName}: NATS connection is not connected.", StringComparison.Ordinal);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenTimeout_ReturnsDegraded(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new NatsOptions
        {
            KeyedService = null,
            Timeout = 0, // Very short timeout to force a timeout
        };

        var optionsMonitor = IOptionsMonitor<NatsOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup connection mock that delays long enough to cause timeout
        var mockConnection = INatsConnection.Mock();

        // Configure the mock so that accessing ConnectionState takes longer than the timeout
        _ = mockConnection.ConnectionState.Returns(() =>
        {
            Thread.Sleep(200); // Delay to force timeout
            return NatsConnectionState.Open;
        });

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<INatsConnection>(mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new NatsHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        var result = await healthCheck.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Degraded);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Degraded", StringComparison.Ordinal);
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CheckHealthAsync_WhenServerNotReachable_ReturnsUnhealthy(
        bool retryOnInitialConnect,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<NatsOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new NatsOptions());

        await using var connection = new NatsConnection(
            NatsOpts.Default with
            {
                Url = "nats://127.0.0.1:1",
                ConnectTimeout = TimeSpan.FromMilliseconds(500),
                RetryOnInitialConnect = retryOnInitialConnect,
            }
        );
        await using var serviceProvider = new ServiceCollection()
            .AddSingleton<INatsConnection>(connection)
            .BuildServiceProvider();

        var healthCheck = new NatsHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        var result = await healthCheck
            .CheckHealthAsync(context, cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);

        // Assert
        _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
    }
}
