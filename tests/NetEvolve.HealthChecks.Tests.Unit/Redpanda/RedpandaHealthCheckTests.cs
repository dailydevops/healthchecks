namespace NetEvolve.HealthChecks.Tests.Unit.Redpanda;

using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Redpanda;
using TUnit.Mocks;

[TestGroup(nameof(Redpanda))]
public sealed class RedpandaHealthCheckTests
{
    private const string TestName = nameof(Redpanda);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<RedpandaOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new RedpandaHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<RedpandaOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new RedpandaHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<RedpandaOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new RedpandaHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WhenDeliveryReportsDisabledAndClusterUnreachable_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new RedpandaOptions
        {
            Mode = ProducerHandleMode.Create,
            Topic = "health",
            Timeout = 10_000,
            Configuration = new ProducerConfig
            {
                // Nothing listens on this port.
                BootstrapServers = "127.0.0.1:1",
                EnableDeliveryReports = false,
                MessageTimeoutMs = 1000,
            },
        };
        var optionsMonitor = IOptionsMonitor<RedpandaOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);
        using var check = new RedpandaHealthCheck(IServiceProvider.Mock(), optionsMonitor);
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
            _ = await Assert.That(options.Configuration.EnableDeliveryReports).IsFalse();
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenRegisteredProducerHasNoDeliveryReports_ShouldNameTheCause(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var producer = IProducer<string, string>.Mock();
        _ = producer
            .ProduceAsync(Any<string>(), Any<Message<string, string>>(), Any<CancellationToken>())
            .Returns(new DeliveryResult<string, string> { Status = PersistenceStatus.NotPersisted });
        await using var serviceProvider = new ServiceCollection()
            .AddSingleton<IProducer<string, string>>(producer.Object)
            .BuildServiceProvider();
        var optionsMonitor = IOptionsMonitor<RedpandaOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new RedpandaOptions { Topic = "health", Timeout = 10_000 });
        using var check = new RedpandaHealthCheck(serviceProvider, optionsMonitor);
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
            _ = await Assert.That(result.Description).Contains("delivery reports");
        }
    }

    [Test]
    [Arguments(true, 1)]
    [Arguments(false, 2)]
    public async Task CheckHealthAsync_WhenProduceFails_ShouldReplaceProducerOnlyAfterFatalError(
        bool isFatal,
        int expectedCalls,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var options = new RedpandaOptions
        {
            Mode = ProducerHandleMode.Create,
            Topic = "health",
            Timeout = 10_000,
            // Nothing listens on this port. The replacement producer gives up after one second.
            Configuration = new ProducerConfig { BootstrapServers = "127.0.0.1:1", MessageTimeoutMs = 1000 },
        };
        var optionsMonitor = IOptionsMonitor<RedpandaOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);
        using var check = new RedpandaHealthCheck(IServiceProvider.Mock(), optionsMonitor);
        var producer = CreateFailingProducer(isFatal);

        // A fatal error cannot be provoked without a broker, so the producer is placed in the cache.
        var producers =
            (ConcurrentDictionary<string, IProducer<string, string>>)
                typeof(RedpandaHealthCheck)
                    .GetField("_producers", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(check)!;
        producers[TestName] = producer.Object;
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var first = await check.CheckHealthAsync(context, cancellationToken);
        var second = await check.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(first.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(second.Status).IsEqualTo(HealthStatus.Unhealthy);
        }

        producer
            .ProduceAsync(Any<string>(), Any<Message<string, string>>(), Any<CancellationToken>())
            .WasCalled(Times.Exactly(expectedCalls));
        producer.Dispose().WasCalled(isFatal ? Times.Once : Times.Never);
    }

    [Test]
    public async Task CheckHealthAsync_WhenRegisteredProducerFailsFatally_ShouldNotDisposeProducer(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var producer = CreateFailingProducer(isFatal: true);
        var serviceProvider = IServiceProvider.Mock();
        _ = serviceProvider.GetService(Any<Type>()).Returns(producer.Object);
        var optionsMonitor = IOptionsMonitor<RedpandaOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new RedpandaOptions { Topic = "health", Timeout = 10_000 });
        using var check = new RedpandaHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var result = await check.CheckHealthAsync(context, cancellationToken);

        // Assert
        _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
        producer.Dispose().WasCalled(Times.Never);
    }

    private static Mock<IProducer<string, string>> CreateFailingProducer(bool isFatal)
    {
        var producer = IProducer<string, string>.Mock();
        _ = producer
            .ProduceAsync(Any<string>(), Any<Message<string, string>>(), Any<CancellationToken>())
            .Throws(
                new ProduceException<string, string>(
                    new Error(
                        isFatal ? ErrorCode.Local_Fatal : ErrorCode.Local_MsgTimedOut,
                        "Simulated error.",
                        isFatal
                    ),
                    new DeliveryResult<string, string>()
                )
            );

        return producer;
    }

    [Test]
    [Arguments(100, null, 30_000)]
    [Arguments(45_000, null, 45_000)]
    [Arguments(Timeout.Infinite, null, null)]
    [Arguments(100, 1_000, 1_000)]
    public async Task CreateConfiguration_WhenMessageTimeoutIsGivenOrNot_ShouldLimitQueuedMessages(
        int timeout,
        int? configured,
        int? expected
    )
    {
        // Arrange
        var configuration = new ProducerConfig { MessageTimeoutMs = configured };
        var options = new RedpandaOptions { Configuration = configuration, Timeout = timeout };

        // Act
        var result = RedpandaHealthCheck.CreateConfiguration(options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.MessageTimeoutMs).IsEqualTo(expected);
            _ = await Assert.That(configuration.MessageTimeoutMs).IsEqualTo(configured);
        }
    }

    [Test]
    public async Task CreateConfiguration_WhenDeliveryTimeoutIsGiven_ShouldNotAddTheOtherName()
    {
        // Arrange
        var configuration = new ProducerConfig();
        configuration.Set("delivery.timeout.ms", "1000");

        // Act
        var result = RedpandaHealthCheck.CreateConfiguration(new RedpandaOptions { Configuration = configuration });

        // Assert
        _ = await Assert.That(result.MessageTimeoutMs).IsNull();
    }
}
