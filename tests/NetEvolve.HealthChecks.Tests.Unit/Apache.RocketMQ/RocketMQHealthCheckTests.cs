namespace NetEvolve.HealthChecks.Tests.Unit.Apache.RocketMQ;

using System;
using System.Diagnostics.Metrics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Apache.RocketMQ;
using TUnit.Mocks;

[TestGroup($"{nameof(Apache)}.{nameof(RocketMQ)}")]
public sealed class RocketMQHealthCheckTests
{
    private const string TestName = $"{nameof(Apache)}.{nameof(RocketMQ)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<RocketMQOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        await using var check = new RocketMQHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<RocketMQOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        await using var check = new RocketMQHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<RocketMQOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        await using var check = new RocketMQHealthCheck(serviceProvider, optionsMonitor);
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

    // The meters are process-wide, so no other test may create a producer meanwhile.
    [Test]
    [NotInParallel]
    public async Task CheckHealthAsync_WhenProxyIsUnreachable_ShouldCreateNewProducerOnlyAfterBackOff(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // Every producer of the client library creates one meter with one instrument.
        var producers = 0;
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.Meter.Name == "Apache.RocketMQ.Client")
                {
                    _ = Interlocked.Increment(ref producers);
                    meterListener.EnableMeasurementEvents(instrument);
                }
            },
        };
        listener.Start();
        var before = Volatile.Read(ref producers);

        // Nothing listens on this port.
        var options = new RocketMQOptions
        {
            Endpoint = "127.0.0.1:1",
            Topic = "health",
            Timeout = Timeout.Infinite,
        };
        var optionsMonitor = IOptionsMonitor<RocketMQOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);
        var timeProvider = new ManualTimeProvider();
        var serviceProvider = IServiceProvider.Mock();
        _ = serviceProvider.GetService(typeof(TimeProvider)).Returns(timeProvider);
        await using var check = new RocketMQHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var first = await check.CheckHealthAsync(context, cancellationToken);
        timeProvider.Timestamp += TimeSpan.FromSeconds(29).Ticks;
        var second = await check.CheckHealthAsync(context, cancellationToken);
        var createdWithinBackOff = Volatile.Read(ref producers) - before;
        timeProvider.Timestamp += TimeSpan.FromSeconds(1).Ticks;
        var third = await check.CheckHealthAsync(context, cancellationToken);
        var createdAfterBackOff = Volatile.Read(ref producers) - before;

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(first.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(second.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(third.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(createdWithinBackOff).IsEqualTo(1);
            _ = await Assert.That(createdAfterBackOff).IsEqualTo(2);
        }
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        public long Timestamp { get; set; }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => Timestamp;
    }
}
