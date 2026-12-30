namespace NetEvolve.HealthChecks.Tests.Unit.Apache.ActiveMq;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Apache.ActiveMq;
using TUnit.Mocks;

[TestGroup($"{nameof(Apache)}.{nameof(ActiveMq)}")]
public sealed class ActiveMqHealthCheckTests
{
    private const string TestName = $"{nameof(Apache)}.{nameof(ActiveMq)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<ActiveMqOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new ActiveMqHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<ActiveMqOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new ActiveMqHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<ActiveMqOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new ActiveMqHealthCheck(serviceProvider, optionsMonitor);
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
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenBrokerNeverAnswers_ShouldEndAfterCancellation(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // The operating system completes the TCP connect, but nobody ever sends a wire format.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        var optionsMonitor = IOptionsMonitor<ActiveMqOptions>.Mock();
        _ = optionsMonitor
            .Get(TestName)
            .Returns(new ActiveMqOptions { BrokerAddress = $"tcp://{listener.LocalEndpoint}", Timeout = 250 });
        var check = new ActiveMqHealthCheck(IServiceProvider.Mock(), optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cancellation.CancelAfter(TimeSpan.FromMilliseconds(500));

        // Act
        var probe = check.CheckHealthAsync(context, cancellation.Token);
        var completed = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(5), cancellationToken));

        // Assert
        _ = await Assert.That(ReferenceEquals(completed, probe)).IsTrue();
    }
}
