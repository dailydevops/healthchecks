namespace NetEvolve.HealthChecks.Tests.Unit.Apache.Pulsar;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using DotPulsar;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Apache.Pulsar;

[TestGroup($"{nameof(Apache)}.{nameof(Pulsar)}")]
public sealed class PulsarHealthCheckTests
{
    private const string TestName = $"{nameof(Apache)}.{nameof(Pulsar)}";

    [Test]
    public async Task CheckHealthAsync_WhenClientNotRegistered_ShouldBeUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .Configure<PulsarOptions>(TestName, opt => opt.Timeout = 1000);

        var serviceProvider = services.BuildServiceProvider();
        var optionsMonitor = serviceProvider.GetRequiredService<IOptionsMonitor<PulsarOptions>>();

        var healthCheck = new PulsarHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        var result = await healthCheck.CheckHealthAsync(context, cancellationToken);

        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Exception).IsTypeOf<InvalidOperationException>();
        }
    }

    [Test]
    [Timeout(30_000)]
    public async Task CheckHealthAsync_WhenBrokerIsUnreachable_ShouldBeUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var serviceUrl = new Uri($"pulsar://127.0.0.1:{GetClosedPort()}");
        await using var client = PulsarClient.Builder().ServiceUrl(serviceUrl).Build();

        var services = new ServiceCollection();
        _ = services
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(client)
            .Configure<PulsarOptions>(TestName, options => options.Timeout = 200);
        await using var provider = services.BuildServiceProvider();

        var healthCheck = new PulsarHealthCheck(
            provider,
            provider.GetRequiredService<IOptionsMonitor<PulsarOptions>>()
        );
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
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: The broker did not respond in time.");
        }
    }

    private static int GetClosedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
