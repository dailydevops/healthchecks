namespace NetEvolve.HealthChecks.Tests.Unit.RabbitMQ;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using global::RabbitMQ.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.RabbitMQ;
using TUnit.Mocks;

[TestGroup(nameof(RabbitMQ))]
public sealed class RabbitMQHealthCheckTests
{
    private const string TestName = nameof(RabbitMQ);

    [Test]
    [SuppressMessage(
        "Reliability",
        "CA2025:Do not pass 'IDisposable' instances into unawaited tasks",
        Justification = "As designed."
    )]
    public async Task CheckHealthAsync_WithKeyedService_UsesKeyedService(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new RabbitMQOptions { KeyedService = "test-key", Timeout = 10000 };

        var optionsMonitor = IOptionsMonitor<RabbitMQOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup connection mock that returns success
        var mockChannel = IChannel.Mock();
        _ = mockChannel.IsOpen.Returns(true);
        var mockConnection = IConnection.Mock();
        _ = mockConnection.CreateChannelAsync(Any(), Any()).Returns(mockChannel);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddKeyedSingleton<IConnection>("test-key", mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new RabbitMQHealthCheck(serviceProvider, optionsMonitor);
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
    [SuppressMessage(
        "Reliability",
        "CA2025:Do not pass 'IDisposable' instances into unawaited tasks",
        Justification = "As designed."
    )]
    public async Task CheckHealthAsync_WithoutKeyedService_UsesDefaultService(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new RabbitMQOptions { KeyedService = null, Timeout = 1000 };

        var optionsMonitor = IOptionsMonitor<RabbitMQOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup connection mock that returns success
        var mockChannel = IChannel.Mock();
        _ = mockChannel.IsOpen.Returns(true);
        var mockConnection = IConnection.Mock();
        _ = mockConnection.CreateChannelAsync(Any(), Any()).Returns(mockChannel);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IConnection>(mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new RabbitMQHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WhenConnectionFails_ReturnsUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new RabbitMQOptions { KeyedService = null, Timeout = 1000 };

        var optionsMonitor = IOptionsMonitor<RabbitMQOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup connection mock that throws an exception
        var mockConnection = IConnection.Mock();
        _ = mockConnection.CreateChannelAsync(Any(), Any()).Throws(new InvalidOperationException("Connection failed"));

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IConnection>(mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new RabbitMQHealthCheck(serviceProvider, optionsMonitor);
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
                .IsEqualTo($"{TestName}: Unexpected error.", StringComparison.Ordinal);
            _ = await Assert.That(result.Exception).IsNotNull();
        }
    }

    [Test]
    [SuppressMessage(
        "Reliability",
        "CA2025:Do not pass 'IDisposable' instances into unawaited tasks",
        Justification = "As designed."
    )]
    public async Task CheckHealthAsync_WithoutKeyedService_DisposesChannel(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new RabbitMQOptions { KeyedService = null, Timeout = 1000 };

        var optionsMonitor = IOptionsMonitor<RabbitMQOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        var mockChannel = IChannel.Mock();
        _ = mockChannel.IsOpen.Returns(true);
        var mockConnection = IConnection.Mock();
        _ = mockConnection.CreateChannelAsync(Any(), Any()).Returns(mockChannel);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IConnection>(mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new RabbitMQHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        _ = await healthCheck.CheckHealthAsync(context, cancellationToken);

        // Assert
        mockChannel.DisposeAsync().WasCalled(Times.Once);
    }

    [Test]
    [SuppressMessage(
        "Reliability",
        "CA2025:Do not pass 'IDisposable' instances into unawaited tasks",
        Justification = "As designed."
    )]
    public async Task CheckHealthAsync_WhenChannelNotOpen_ReturnsUnhealthyAndDisposesChannel(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new RabbitMQOptions { KeyedService = null, Timeout = 1000 };

        var optionsMonitor = IOptionsMonitor<RabbitMQOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        var mockChannel = IChannel.Mock();
        _ = mockChannel.IsOpen.Returns(false);
        var mockConnection = IConnection.Mock();
        _ = mockConnection.CreateChannelAsync(Any(), Any()).Returns(mockChannel);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IConnection>(mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new RabbitMQHealthCheck(serviceProvider, optionsMonitor);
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
                .IsEqualTo($"{TestName}: Failed to create a channel to RabbitMQ.", StringComparison.Ordinal);
        }
        mockChannel.DisposeAsync().WasCalled(Times.Once);
    }

    [Test]
    [SuppressMessage(
        "Reliability",
        "CA2025:Do not pass 'IDisposable' instances into unawaited tasks",
        Justification = "As designed."
    )]
    public async Task CheckHealthAsync_WhenTimeout_ReturnsDegraded(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new RabbitMQOptions
        {
            KeyedService = null,
            Timeout = 1, // Very short timeout to force a timeout
        };

        var optionsMonitor = IOptionsMonitor<RabbitMQOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        // Setup connection mock that delays long enough to cause timeout
        var mockChannel = IChannel.Mock();
        _ = mockChannel.IsOpen.Returns(true);
        var mockConnection = IConnection.Mock();
        _ = mockConnection
            .CreateChannelAsync(Any(), Any())
            .ReturnsAsync(() => DelayedChannelAsync(mockChannel, cancellationToken));

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IConnection>(mockConnection);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new RabbitMQHealthCheck(serviceProvider, optionsMonitor);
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
    [SuppressMessage(
        "Reliability",
        "CA2025:Do not pass 'IDisposable' instances into unawaited tasks",
        Justification = "As designed."
    )]
    public async Task CheckHealthAsync_WhenCanceledWhileChannelOpens_DisposesTheChannel(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var openOk = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var disposed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var opening = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var mockChannel = IChannel.Mock();
        _ = mockChannel.IsOpen.Returns(true);
        _ = mockChannel.DisposeAsync().Callback(() => disposed.TrySetResult());
        var mockConnection = IConnection.Mock();
        // Like the client, a canceled call never hands out the channel.
        _ = mockConnection
            .CreateChannelAsync(Any(), Any())
            .ReturnsAsync(
                (CreateChannelOptions? channelOptions, CancellationToken token) =>
                {
                    _ = opening.TrySetResult();
                    return OpenChannelAsync(mockChannel, openOk, token);
                }
            );

        var optionsMonitor = IOptionsMonitor<RabbitMQOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new RabbitMQOptions { Timeout = 10_000 });
        var resolved = 0;
        var joining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var serviceProvider = new ServiceCollection()
            .AddTransient<IConnection>(provider =>
            {
                // Every probe resolves the connection right before it asks for a channel.
                if (Interlocked.Increment(ref resolved) == 2)
                {
                    _ = joining.TrySetResult();
                }

                return mockConnection;
            })
            .BuildServiceProvider();
        var healthCheck = new RabbitMQHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };
        using var probe = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var canceled = healthCheck.CheckHealthAsync(context, probe.Token);
        // The probe runs on its own thread, so wait until it opens the channel.
        await opening.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        await probe.CancelAsync();
        _ = await Assert
            .That(async () => await canceled.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken))
            .Throws<OperationCanceledException>();
        var next = healthCheck.CheckHealthAsync(context, cancellationToken);
        // The next probe has to join the pending channel before the broker answers.
        await joining.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        await Task.Delay(100, cancellationToken);
        _ = openOk.TrySetResult();

        // Assert
        await disposed.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        var result = await next.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Healthy);
        mockConnection.CreateChannelAsync(Any(), Any()).WasCalled(Times.Once);
        mockChannel.DisposeAsync().WasCalled(Times.Once);

        // A completed creation is not reused.
        _ = await healthCheck.CheckHealthAsync(context, cancellationToken);
        mockConnection.CreateChannelAsync(Any(), Any()).WasCalled(Times.Exactly(2));
        mockChannel.DisposeAsync().WasCalled(Times.Exactly(2));
    }

    [Test]
    [SuppressMessage(
        "Reliability",
        "CA2025:Do not pass 'IDisposable' instances into unawaited tasks",
        Justification = "As designed."
    )]
    public async Task AddRabbitMQ_WhenOnlyClientIsRegistered_ShouldBeHealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var mockChannel = IChannel.Mock();
        _ = mockChannel.IsOpen.Returns(true);
        var mockConnection = IConnection.Mock();
        _ = mockConnection.CreateChannelAsync(Any(), Any()).Returns(mockChannel);

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<IConnection>(mockConnection);
        _ = services.AddHealthChecks().AddRabbitMQ(TestName);
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider
            .GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

        // Assert
        _ = await Assert.That(report.Entries[TestName].Description).IsEqualTo($"{TestName}: Healthy");
    }

    private static async Task<IChannel> OpenChannelAsync(
        IChannel channel,
        TaskCompletionSource openOk,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await openOk.Task.WaitAsync(cancellationToken);
        return channel;
    }

    // Genuinely delays before completing, so the created channel task stays pending long
    // enough for the health check's timeout to elapse first.
    private static async Task<IChannel> DelayedChannelAsync(
        IChannel channel,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await Task.Delay(1000, cancellationToken);
        return channel;
    }
}
