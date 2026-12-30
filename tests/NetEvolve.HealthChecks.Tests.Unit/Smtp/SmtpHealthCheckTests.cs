namespace NetEvolve.HealthChecks.Tests.Unit.Smtp;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Smtp;
using TUnit.Mocks;

[TestGroup(nameof(Smtp))]
public sealed class SmtpHealthCheckTests
{
    private const string TestName = "Smtp";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<SmtpOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new SmtpHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<SmtpOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new SmtpHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<SmtpOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new SmtpHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WhenServerRejectsAfterTimeout_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
#pragma warning disable CA2025 // The task is awaited before the listener is disposed
        var server = RejectLateAsync(listener, cancellationToken);
#pragma warning restore CA2025

        await using var provider = CreateServiceProvider(port);

        // Act
        var report = await provider
            .GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        await server.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Entries[TestName].Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(report.Entries[TestName].Exception).IsNotNull();
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenServerNeverAnswers_ShouldGiveUpAndReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange, the operating system establishes the connection, but nobody answers it
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        await using var provider = CreateServiceProvider(((IPEndPoint)listener.LocalEndpoint).Port);

        // Act, the check gives up after 30 seconds
        var report = await provider
            .GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(60), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Entries[TestName].Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(report.Entries[TestName].Exception).IsTypeOf<TimeoutException>();
        }
    }

    private static ServiceProvider CreateServiceProvider(int port)
    {
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddSmtp(TestName, options =>
            {
                options.Host = "127.0.0.1";
                options.Port = port;
                options.SecureSocketOptions = SecureSocketOptions.None;
                options.Timeout = 100;
            });
        return services.BuildServiceProvider();
    }

    // Answers after the timeout of the check, and refuses the session instead of greeting the client.
    private static async Task RejectLateAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = connection.GetStream();
        await Task.Delay(1000, cancellationToken);
        await stream.WriteAsync("554 5.3.2 Service not available\r\n"u8.ToArray(), cancellationToken);
    }
}
