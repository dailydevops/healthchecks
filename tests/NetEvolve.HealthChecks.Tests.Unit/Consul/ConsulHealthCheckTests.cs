namespace NetEvolve.HealthChecks.Tests.Unit.Consul;

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Consul;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
using TUnit.Mocks;

[TestGroup(nameof(Consul))]
public sealed class ConsulHealthCheckTests
{
    private const string TestName = nameof(Consul);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<ConsulOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new ConsulHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<ConsulOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new ConsulHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<ConsulOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new ConsulHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WhenConnectionIsRefused_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var endpoint = new RefusedEndpoint();
        using var client = new global::Consul.ConsulClient(config => config.Address = new Uri(endpoint.Address));

        // Act
        var entry = await HealthCheckRunner.RunAsync(
            healthChecks =>
                healthChecks
                    .AddConsul(TestName, options => options.Timeout = 10_000)
                    .Services.AddSingleton<global::Consul.IConsulClient>(client),
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsTypeOf<HttpRequestException>();
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenClusterHasNoLeader_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var server = await LocalHttpServer.StartAsync(
            context => context.Response.WriteAsJsonAsync("", context.RequestAborted),
            cancellationToken
        );
        using var client = new global::Consul.ConsulClient(config => config.Address = new Uri(server.GetAddress()));

        // Act
        var entry = await HealthCheckRunner.RunAsync(
            healthChecks =>
                healthChecks
                    .AddConsul(TestName, options => options.Timeout = 10_000)
                    .Services.AddSingleton<global::Consul.IConsulClient>(client),
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsNull();
        }
    }
}
