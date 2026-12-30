namespace NetEvolve.HealthChecks.Tests.Unit.Mosquitto;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MQTTnet;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Mosquitto;
using TUnit.Mocks;

[TestGroup(nameof(Mosquitto))]
public sealed class MosquittoHealthCheckTests
{
    private const string TestName = nameof(Mosquitto);

    [Test]
    public async Task CheckHealthAsync_WithKeyedService_UsesKeyedService(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new MosquittoOptions { KeyedService = "test-key", Timeout = 10000 };

        var optionsMonitor = IOptionsMonitor<MosquittoOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup client mock that returns success
        var mockClient = IMqttClient.Mock();
        _ = mockClient.IsConnected.Returns(true);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddKeyedSingleton<IMqttClient>("test-key", mockClient);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new MosquittoHealthCheck(serviceProvider, optionsMonitor);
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
        var options = new MosquittoOptions { KeyedService = null, Timeout = 1000 };

        var optionsMonitor = IOptionsMonitor<MosquittoOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup client mock that returns success
        var mockClient = IMqttClient.Mock();
        _ = mockClient.IsConnected.Returns(true);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IMqttClient>(mockClient);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new MosquittoHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WhenClientNotConnected_ReturnsUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new MosquittoOptions { KeyedService = null, Timeout = 1000 };

        var optionsMonitor = IOptionsMonitor<MosquittoOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup client mock that returns not connected
        var mockClient = IMqttClient.Mock();
        _ = mockClient.IsConnected.Returns(false);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IMqttClient>(mockClient);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new MosquittoHealthCheck(serviceProvider, optionsMonitor);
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
                .IsEqualTo($"{TestName}: Mosquitto health check failed.", StringComparison.Ordinal);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenBrokerRespondsSlowly_ReturnsDegraded(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var mockClient = IMqttClient.Mock();
        _ = mockClient.IsConnected.Returns(true);
        _ = mockClient.PingAsync(Any()).ReturnsAsync(() => Task.Delay(1000, cancellationToken));

        // Act
        var result = await CheckAsync(mockClient, timeout: 50, cancellationToken);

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
        var mockClient = IMqttClient.Mock();
        _ = mockClient.IsConnected.Returns(true);
        _ = mockClient.PingAsync(Any()).ReturnsAsync(() => Task.FromException(exception));

        // Act
        var result = await CheckAsync(mockClient, timeout: 1000, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Exception).IsSameReferenceAs(exception);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenPingIsStillPending_DoesNotSendAnotherPing(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var response = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var mockClient = IMqttClient.Mock();
        _ = mockClient.IsConnected.Returns(true);
        _ = mockClient.PingAsync(Any()).ReturnsAsync(() => response.Task.WaitAsync(cancellationToken));

        // Act
        var first = CheckAsync(mockClient, timeout: 10_000, cancellationToken);
        var second = CheckAsync(mockClient, timeout: 10_000, cancellationToken);
        // The probes run on the thread pool, both have to wait for the ping before it is answered.
        await Task.Delay(500, cancellationToken);
        _ = response.TrySetResult();
        var results = await Task.WhenAll(first, second);
        mockClient.PingAsync(Any()).WasCalled(Times.Once);
        _ = await CheckAsync(mockClient, timeout: 10_000, cancellationToken);

        // Assert
        _ = await Assert.That(results.Select(result => result.Status)).ContainsOnly(s => s == HealthStatus.Healthy);
        mockClient.PingAsync(Any()).WasCalled(Times.Exactly(2));
    }

    private static async Task<HealthCheckResult> CheckAsync(
        IMqttClient client,
        int timeout,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var optionsMonitor = IOptionsMonitor<MosquittoOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new MosquittoOptions { Timeout = timeout });
        await using var serviceProvider = new ServiceCollection().AddSingleton(client).BuildServiceProvider();
        var healthCheck = new MosquittoHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        return await healthCheck.CheckHealthAsync(context, cancellationToken);
    }
}
