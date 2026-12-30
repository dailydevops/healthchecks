namespace NetEvolve.HealthChecks.Tests.Unit.OCI;

using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;

/// <summary>
/// The emulator of the integration tests cannot put every resource into an unusable state.
/// </summary>
[TestGroup(nameof(OCI))]
public sealed class LifecycleStateTests
{
    private const int Timeout = 30_000;

    [Test]
    [Arguments("Functions", "ACTIVE", HealthStatus.Healthy)]
    [Arguments("Functions", "UPDATING", HealthStatus.Healthy)]
    [Arguments("Functions", "FAILED", HealthStatus.Unhealthy)]
    [Arguments("KeyManagement", "ENABLED", HealthStatus.Healthy)]
    [Arguments("KeyManagement", "UPDATING", HealthStatus.Healthy)]
    [Arguments("KeyManagement", "DISABLED", HealthStatus.Unhealthy)]
    [Arguments("NoSQL", "ACTIVE", HealthStatus.Healthy)]
    [Arguments("NoSQL", "UPDATING", HealthStatus.Healthy)]
    [Arguments("NoSQL", "FAILED", HealthStatus.Unhealthy)]
    [Arguments("Notifications", "ACTIVE", HealthStatus.Healthy)]
    [Arguments("Notifications", "DELETING", HealthStatus.Unhealthy)]
    [Arguments("Secrets", "ACTIVE", HealthStatus.Healthy)]
    [Arguments("Secrets", "UPDATING", HealthStatus.Healthy)]
    [Arguments("Secrets", "PENDING_DELETION", HealthStatus.Unhealthy)]
    [Arguments("Streaming", "ACTIVE", HealthStatus.Healthy)]
    [Arguments("Streaming", "UPDATING", HealthStatus.Healthy)]
    [Arguments("Streaming", "FAILED", HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenLifecycleState_ShouldReturnExpectedStatus(
        string service,
        string lifecycleState,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
#pragma warning disable CA2025 // The task is awaited before the listener is disposed
        var server = RespondAsync(listener, lifecycleState, cancellationToken);
#pragma warning restore CA2025

        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        OciHealthCheck.Add(services, service, listener, Timeout);
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);
        await server;

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(expected);
            _ = await Assert.That(report.Entries["Test"].Exception).IsNull();
        }
    }

    private static async Task RespondAsync(
        TcpListener listener,
        string lifecycleState,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = connection.GetStream();
        _ = await stream.ReadAsync(new byte[16_384], cancellationToken);

        var body = $"{{\"lifecycleState\":\"{lifecycleState}\"}}";
        var response =
            $"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n{body}";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(response), cancellationToken);
    }
}
