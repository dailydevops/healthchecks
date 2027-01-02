namespace NetEvolve.HealthChecks.Tests.Unit.Snowflake;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Snowflake;
using TUnit.Mocks;

[TestGroup(nameof(Snowflake))]
public sealed class SnowflakeSilentServerTests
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

        var optionsMonitor = IOptionsMonitor<SnowflakeOptions>.Mock();
        _ = optionsMonitor
            .Get(TestName)
            .Returns(
                new SnowflakeOptions
                {
                    ConnectionString =
                        $"account=test;user=test;password=test;host=127.0.0.1;port={port};scheme=http;connection_timeout=2;maxHttpRetries=1;poolingEnabled=false",
                }
            );
        var check = new SnowflakeHealthCheck(optionsMonitor);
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
