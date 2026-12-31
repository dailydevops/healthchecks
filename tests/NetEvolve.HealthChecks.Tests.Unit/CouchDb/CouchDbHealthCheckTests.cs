namespace NetEvolve.HealthChecks.Tests.Unit.CouchDb;

using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.CouchDb;
using TUnit.Mocks;

[TestGroup(nameof(CouchDb))]
public sealed class CouchDbHealthCheckTests
{
    private const string TestName = nameof(CouchDb);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var serviceProvider = IServiceProvider.Mock();
        var optionsMonitor = IOptionsMonitor<CouchDbOptions>.Mock();
        using var check = new CouchDbHealthCheck(serviceProvider, optionsMonitor);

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
        var serviceProvider = IServiceProvider.Mock();
        var optionsMonitor = IOptionsMonitor<CouchDbOptions>.Mock();

        using var check = new CouchDbHealthCheck(serviceProvider, optionsMonitor);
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
        var serviceProvider = IServiceProvider.Mock();
        var optionsMonitor = IOptionsMonitor<CouchDbOptions>.Mock();

        using var check = new CouchDbHealthCheck(serviceProvider, optionsMonitor);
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
    [Arguments("200 OK", true)]
    [Arguments("404 Object Not Found", false)]
    public async Task DefaultCommandAsync_WhenServerResponds_ShouldReflectStatusCode(
        string status,
        bool expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
#pragma warning disable CA2025 // The task is awaited before the listener is disposed
        var serverTask = RespondOnceAsync(listener, status, cancellationToken);
#pragma warning restore CA2025
        await using var client = CouchDbHealthCheck.CreateClient($"http://user:p%40ss@{listener.LocalEndpoint}");

        var result = await CouchDbHealthCheck.DefaultCommandAsync(client, "database", cancellationToken);
        var request = await serverTask;

        using (Assert.Multiple())
        {
            _ = await Assert.That(result).IsEqualTo(expected);
            _ = await Assert.That(request).StartsWith("HEAD /database ");
            // Basic authentication of "user:p@ss".
            _ = await Assert.That(request).Contains("Basic dXNlcjpwQHNz");
        }
    }

    [Test]
    public async Task DefaultCommandAsync_WhenNoCredentials_ShouldNotSendAuthorization(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
#pragma warning disable CA2025 // The task is awaited before the listener is disposed
        var serverTask = RespondOnceAsync(listener, "200 OK", cancellationToken);
#pragma warning restore CA2025
        await using var client = CouchDbHealthCheck.CreateClient($"http://{listener.LocalEndpoint}");

        var result = await CouchDbHealthCheck.DefaultCommandAsync(client, "database", cancellationToken);
        var request = await serverTask;

        using (Assert.Multiple())
        {
            _ = await Assert.That(result).IsTrue();
            _ = await Assert.That(request).DoesNotContain("Authorization");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenCalledRepeatedly_ShouldReuseConnection(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var options = new CouchDbOptions
        {
            ConnectionString = $"http://{listener.LocalEndpoint}",
            DatabaseName = "database",
            Timeout = Timeout.Infinite,
        };
        var optionsMonitor = IOptionsMonitor<CouchDbOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);
        using var check = new CouchDbHealthCheck(IServiceProvider.Mock(), optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        // The server accepts a single connection, a second one would never be answered.
#pragma warning disable CA2025 // The task is awaited before the listener is disposed
        var serverTask = RespondAsync(listener, responses: 2, cancellationToken);
#pragma warning restore CA2025
        var first = await check.CheckHealthAsync(context, cancellationToken);
        var second = await check
            .CheckHealthAsync(context, cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        await serverTask;

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(first.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(second.Status).IsEqualTo(HealthStatus.Healthy);
        }
    }

    private static async Task RespondAsync(TcpListener listener, int responses, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = connection.GetStream();

        for (var i = 0; i < responses; i++)
        {
            _ = await stream.ReadAsync(new byte[4096], cancellationToken);
            await stream.WriteAsync("HTTP/1.1 200 OK\r\nContent-Length: 0\r\n\r\n"u8.ToArray(), cancellationToken);
        }
    }

    private static async Task<string> RespondOnceAsync(
        TcpListener listener,
        string status,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = connection.GetStream();

        var buffer = new byte[4096];
        var length = await stream.ReadAsync(buffer, cancellationToken);
        await stream.WriteAsync(
            Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"),
            cancellationToken
        );

        return Encoding.ASCII.GetString(buffer, 0, length);
    }
}
