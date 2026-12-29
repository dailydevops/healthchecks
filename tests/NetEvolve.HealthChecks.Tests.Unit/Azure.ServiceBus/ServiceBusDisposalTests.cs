namespace NetEvolve.HealthChecks.Tests.Unit.Azure.ServiceBus;

using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.ServiceBus;

[TestGroup($"{nameof(Azure)}.{nameof(ServiceBus)}")]
public sealed class ServiceBusDisposalTests
{
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CheckHealthAsync_WhenPeekMode_ShouldDisposeReceiver(
        bool useSubscription,
        bool peekFails,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var client = new TrackingServiceBusClient();
        client.Receiver.PeekException = peekFails ? new InvalidOperationException("Simulated failure.") : null;

        await using var serviceProvider = BuildServiceProvider(client, useSubscription, Timeout.Infinite);

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(peekFails ? HealthStatus.Unhealthy : HealthStatus.Healthy);
            _ = await Assert.That(client.Receiver.IsDisposed).IsTrue();
            _ = await Assert.That(client.IsDisposed).IsFalse();
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CheckHealthAsync_WhenPeekModeTimesOut_ShouldDisposeReceiver(
        bool useSubscription,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var client = new TrackingServiceBusClient();
        client.Receiver.PeekIsSlow = true;
        await using var serviceProvider = BuildServiceProvider(client, useSubscription, 10);

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Degraded);
            _ = await Assert.That(client.Receiver.IsDisposed).IsTrue();
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Dispose_WhenClientsAreCached_ShouldDisposeClients(bool disposeFails)
    {
        // Arrange
        using var clientFactory = new ServiceBusClientFactory();
        await using var client = new TrackingServiceBusClient();
        client.DisposeException = disposeFails ? new InvalidOperationException("Simulated failure.") : null;

        // There is no public seam to inject a client into the private cache.
        var clientsField = typeof(ServiceBusClientFactory).GetField(
            "_serviceBusClients",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var clients = (ConcurrentDictionary<string, ServiceBusClient>)clientsField!.GetValue(clientFactory)!;
        _ = clients.TryAdd("test", client);

        // Act
        ((IDisposable)clientFactory).Dispose();
        client.DisposeException = null;

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(client.IsDisposed).IsTrue();
            _ = await Assert.That(clients).IsEmpty();
        }
    }

    private static ServiceProvider BuildServiceProvider(ServiceBusClient client, bool useSubscription, int timeout)
    {
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<ServiceBusClient>(client);
        var builder = services.AddHealthChecks();
        _ = useSubscription ? builder.AddAzureServiceBusSubscription("test", options =>
            {
                options.Mode = ClientCreationMode.ServiceProvider;
                options.EnablePeekMode = true;
                options.TopicName = "topic";
                options.SubscriptionName = "subscription";
                options.Timeout = timeout;
            }) : builder.AddAzureServiceBusQueue("test", options =>
            {
                options.Mode = ClientCreationMode.ServiceProvider;
                options.EnablePeekMode = true;
                options.QueueName = "queue";
                options.Timeout = timeout;
            });
        return services.BuildServiceProvider();
    }
}
