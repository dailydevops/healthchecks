namespace NetEvolve.HealthChecks.Tests.Unit.Firebird;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Firebird;
using TUnit.Mocks;

[TestGroup(nameof(Firebird))]
public sealed class FirebirdSilentServerTests
{
    private const string TestName = "Test";

    [Test]
    public async Task CheckHealthAsync_WhenServerAcceptsButNeverAnswers_ShouldEndAfterConnectionTimeout(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var optionsMonitor = IOptionsMonitor<FirebirdOptions>.Mock();
        _ = optionsMonitor
            .Get(TestName)
            .Returns(
                new FirebirdOptions
                {
                    ConnectionString =
                        $"DataSource=127.0.0.1;Port={port};Database=test;User=test;Password=test;Pooling=false;Connection Timeout=2",
                }
            );
        var check = new FirebirdHealthCheck(optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };
        using var cleanup = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var cleanupToken = cleanup.Token;

        // Act, the connection is accepted, but the server side never sends a byte
        var probe = Task.Run(() => check.CheckHealthAsync(context, cleanupToken), cancellationToken);
        using var connection = await listener
            .AcceptTcpClientAsync(cancellationToken)
            .AsTask()
            .WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
        _ = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(8), cancellationToken));
        var ended = probe.IsCompleted;

        // Cleanup, releases a probe that is still waiting
        await cleanup.CancelAsync();
        connection.Close();
        _ = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(1), cancellationToken));

        // Assert
        _ = await Assert.That(ended).IsTrue();
    }
}
