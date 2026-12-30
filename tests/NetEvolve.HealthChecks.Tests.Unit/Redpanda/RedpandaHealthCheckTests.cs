namespace NetEvolve.HealthChecks.Tests.Unit.Redpanda;

using System;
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
}
