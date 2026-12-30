namespace NetEvolve.HealthChecks.Tests.Unit.Azure.EventHubs;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Messaging.EventHubs;
using global::Azure.Messaging.EventHubs.Producer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.EventHubs;
using TUnit.Mocks;

[TestGroup($"{nameof(Azure)}.{nameof(EventHubs)}")]
public sealed class EventHubsHealthCheckTests
{
    private const string TestName = $"{nameof(Azure)}.{nameof(EventHubs)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<EventHubsOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new EventHubsHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<EventHubsOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new EventHubsHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<EventHubsOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns((EventHubsOptions)null!);
        var serviceProvider = IServiceProvider.Mock();
        var check = new EventHubsHealthCheck(serviceProvider, optionsMonitor);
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
    [Arguments("payments", HealthStatus.Unhealthy)]
    [Arguments("ORDERS", HealthStatus.Healthy)]
    public async Task CheckHealthAsync_WhenClientIsRegistered_ShouldCompareTheEventHubNames(
        string eventHubName,
        HealthStatus expectedStatus,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var client = new FakeProducerClient("orders");
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<EventHubProducerClient>(client);
        _ = services
            .AddHealthChecks()
            .AddAzureEventHubs(TestName, options =>
            {
                options.Mode = ClientCreationMode.ServiceProvider;
                options.EventHubName = eventHubName;
                options.Timeout = Timeout.Infinite;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        var entry = report.Entries[TestName];
        var description =
            expectedStatus == HealthStatus.Healthy
                ? $"{TestName}: Healthy"
                : $"{TestName}: The registered client is bound to the event hub 'orders', but '{eventHubName}' is configured.";
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(expectedStatus);
            _ = await Assert.That(entry.Description).IsEqualTo(description);
        }
    }

    private sealed class FakeProducerClient(string eventHubName)
        : EventHubProducerClient(
            "Endpoint=sb://unit-test.servicebus.windows.net/;SharedAccessKeyName=test;SharedAccessKey=dGVzdA==",
            eventHubName
        )
    {
        public override Task<EventHubProperties> GetEventHubPropertiesAsync(
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                EventHubsModelFactory.EventHubProperties(EventHubName, DateTimeOffset.UnixEpoch, ["0"])
            );
        }
    }
}
