namespace NetEvolve.HealthChecks.Tests.Unit.InfluxDB;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::InfluxDB.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.InfluxDB;
using TUnit.Mocks;

[TestGroup(nameof(InfluxDB))]
public sealed class InfluxDBHealthCheckTests
{
    private const string TestName = nameof(InfluxDB);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var serviceProvider = IServiceProvider.Mock();
        var optionsMonitor = IOptionsMonitor<InfluxDBOptions>.Mock();
        var check = new InfluxDBHealthCheck(serviceProvider, optionsMonitor);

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
        var serviceProvider = IServiceProvider.Mock();
        var optionsMonitor = IOptionsMonitor<InfluxDBOptions>.Mock();

        var check = new InfluxDBHealthCheck(serviceProvider, optionsMonitor);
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
        var serviceProvider = IServiceProvider.Mock();
        var optionsMonitor = IOptionsMonitor<InfluxDBOptions>.Mock();

        var check = new InfluxDBHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WithKeyedService_ShouldUseKeyedService(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new InfluxDBOptions
        {
            KeyedService = "test-key",
            Timeout = 100,
            PingAsync = async (_, cancellationToken) =>
            {
                await Task.Delay(0, cancellationToken);
                return true;
            },
        };

        var optionsMonitor = IOptionsMonitor<InfluxDBOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        var client = IInfluxDBClient.Mock();

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddKeyedSingleton<IInfluxDBClient>("test-key", client);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new InfluxDBHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WithoutKeyedService_ShouldUseDefaultService(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new InfluxDBOptions
        {
            KeyedService = null,
            Timeout = 1000,
            PingAsync = async (_, cancellationToken) =>
            {
                await Task.Delay(0, cancellationToken);
                return true;
            },
        };

        var optionsMonitor = IOptionsMonitor<InfluxDBOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        var client = IInfluxDBClient.Mock();

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IInfluxDBClient>(client);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new InfluxDBHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WhenConnectionFails_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new InfluxDBOptions
        {
            KeyedService = null,
            Timeout = 1000,
            PingAsync = async (_, cancellationToken) =>
            {
                await Task.Delay(0, cancellationToken);
                throw new InvalidOperationException("test");
            },
        };

        var optionsMonitor = IOptionsMonitor<InfluxDBOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        var client = IInfluxDBClient.Mock();

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IInfluxDBClient>(client);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new InfluxDBHealthCheck(serviceProvider, optionsMonitor);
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
                .Contains($"{TestName}: Unexpected error.", StringComparison.Ordinal);
            _ = await Assert.That(result.Exception).IsNotNull();
        }
    }

    [Test]
    [Arguments(10)]
    [Arguments(Timeout.Infinite)]
    public async Task CheckHealthAsync_WhenCancelledAfterTimeoutElapsed_ShouldStopWaiting(
        int timeout,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange, the client has no token parameter and never answers
        using var release = new CancellationTokenSource();
        var releaseToken = release.Token;
        var client = IInfluxDBClient.Mock();
        _ = client
            .PingAsync()
            .ReturnsAsync(async () =>
            {
                await Task.Delay(Timeout.Infinite, releaseToken);
                return true;
            });

        await using var serviceProvider = new ServiceCollection()
            .AddSingleton<IInfluxDBClient>(client)
            .BuildServiceProvider();
        var optionsMonitor = IOptionsMonitor<InfluxDBOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new InfluxDBOptions { Timeout = timeout });

        var check = new InfluxDBHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act, cancel well after the configured timeout has elapsed
        var probe = check.CheckHealthAsync(context, caller.Token);
        await Task.Delay(500, cancellationToken);
        await caller.CancelAsync();
        _ = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(5), cancellationToken));
        var stoppedWaiting = probe.IsCompleted;
        await release.CancelAsync();

        // Assert
        _ = await Assert.That(stoppedWaiting).IsTrue();
    }
}
