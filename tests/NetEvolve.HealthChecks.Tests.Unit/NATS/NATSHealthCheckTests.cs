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
        _ = mockConnection.Opts.Returns(NatsOpts.Default);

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
        _ = mockConnection.Opts.Returns(NatsOpts.Default);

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
        _ = mockConnection.Opts.Returns(NatsOpts.Default);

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

    [Test]
    public async Task CheckHealthAsync_WhenServerRespondsSlowly_ReturnsDegraded(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var mockConnection = INatsConnection.Mock();
        _ = mockConnection.ConnectionState.Returns(NatsConnectionState.Open);
        _ = mockConnection.Opts.Returns(NatsOpts.Default);
        _ = mockConnection
            .PingAsync(Any())
            .ReturnsAsync(() => DelayedPingAsync(TimeSpan.FromSeconds(1), cancellationToken));

        // Act
        var result = await CheckAsync(mockConnection, timeout: 50, cancellationToken);

        // Assert
        _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Degraded);
    }

    [Test]
    public async Task CheckHealthAsync_WhenPingFails_ReturnsUnhealthyWithException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var exception = new InvalidOperationException("Ping failed");
        var mockConnection = INatsConnection.Mock();
        _ = mockConnection.ConnectionState.Returns(NatsConnectionState.Open);
        _ = mockConnection.Opts.Returns(NatsOpts.Default);
        _ = mockConnection.PingAsync(Any()).Throws(exception);

        // Act
        var result = await CheckAsync(mockConnection, timeout: 1000, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Exception).IsSameReferenceAs(exception);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenServerNeverResponds_ReturnsUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var mockConnection = INatsConnection.Mock();
        _ = mockConnection.ConnectionState.Returns(NatsConnectionState.Open);
        _ = mockConnection.Opts.Returns(NatsOpts.Default with { CommandTimeout = TimeSpan.FromMilliseconds(100) });
        _ = mockConnection
            .PingAsync(Any())
            .ReturnsAsync((CancellationToken token) => DelayedPingAsync(Timeout.InfiniteTimeSpan, token));

        // Act
        var result = await CheckAsync(mockConnection, timeout: 50, cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

        // Assert
        _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
    }

    [Test]
    public async Task CheckHealthAsync_WhenConnectIsStillPending_DoesNotStartAnotherConnect(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // Without `RunContinuationsAsynchronously`, the connect call is completed as soon as `TrySetException` returns.
        var pending = new TaskCompletionSource();
        var mockConnection = INatsConnection.Mock();
        // With `RetryOnInitialConnect`, the client is `Closed` between two attempts while `ConnectAsync` keeps running.
        _ = mockConnection.ConnectionState.Returns(NatsConnectionState.Closed);
        _ = mockConnection.Opts.Returns(NatsOpts.Default with { ConnectTimeout = TimeSpan.FromMilliseconds(100) });
        _ = mockConnection.ConnectAsync().ReturnsAsync(() => new ValueTask(pending.Task.WaitAsync(cancellationToken)));

        // Act
        var results = await Task.WhenAll(
            CheckAsync(mockConnection, timeout: 5000, cancellationToken),
            CheckAsync(mockConnection, timeout: 5000, cancellationToken)
        );
        _ = await CheckAsync(mockConnection, timeout: 5000, cancellationToken);

        // Assert
        _ = await Assert.That(results.Select(result => result.Status)).ContainsOnly(s => s == HealthStatus.Unhealthy);
        mockConnection.ConnectAsync().WasCalled(Times.Once);

        // A completed call is not reused.
        _ = pending.TrySetException(new InvalidOperationException("Connect failed"));
        _ = await CheckAsync(mockConnection, timeout: 5000, cancellationToken);
        mockConnection.ConnectAsync().WasCalled(Times.Exactly(2));
    }

    [Test]
    public async Task CheckHealthAsync_WhenConnectIsInProgress_WaitsForIt(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var state = NatsConnectionState.Connecting;
        var mockConnection = INatsConnection.Mock();
        _ = mockConnection.ConnectionState.Returns(() => state);
        _ = mockConnection.Opts.Returns(NatsOpts.Default);
        _ = mockConnection.ConnectAsync().Callback(() => state = NatsConnectionState.Open);

        // Act
        var result = await CheckAsync(mockConnection, timeout: 5000, cancellationToken);

        // Assert
        _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Healthy);
    }

    private static async Task<HealthCheckResult> CheckAsync(
        INatsConnection connection,
        int timeout,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var optionsMonitor = IOptionsMonitor<NatsOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new NatsOptions { Timeout = timeout });
        await using var serviceProvider = new ServiceCollection().AddSingleton(connection).BuildServiceProvider();
        var healthCheck = new NatsHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        return await healthCheck.CheckHealthAsync(context, cancellationToken);
    }

    private static async ValueTask<TimeSpan> DelayedPingAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await Task.Delay(delay, cancellationToken);
        return delay;
    }
}
