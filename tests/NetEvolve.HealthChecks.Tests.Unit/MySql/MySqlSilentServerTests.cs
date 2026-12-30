namespace NetEvolve.HealthChecks.Tests.Unit.MySql;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.MySql;
using TUnit.Mocks;

[TestGroup(nameof(MySql))]
public sealed class MySqlSilentServerTests
{
    private const string TestName = "Test";

    [Test]
    [Arguments(true, 60)] // Only the caller can end the probe in time
    [Arguments(false, 2)] // Only the connection timeout can end the probe in time
    public async Task CheckHealthAsync_WhenServerAcceptsButNeverAnswers_ShouldEnd(
        bool cancelCaller,
        int connectionTimeout,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var optionsMonitor = IOptionsMonitor<MySqlOptions>.Mock();
        _ = optionsMonitor
            .Get(TestName)
            .Returns(
                new MySqlOptions
                {
                    ConnectionString =
                        $"Server=127.0.0.1;Port={port};User ID=test;Password=test;Pooling=false;Connection Timeout={connectionTimeout}",
                }
            );
        var check = new MySqlHealthCheck(optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var callerToken = caller.Token;

        // Act, the connection is accepted, but the server greeting is never sent
        var probe = Task.Run(() => check.CheckHealthAsync(context, callerToken), cancellationToken);
        using var connection = await listener
            .AcceptTcpClientAsync(cancellationToken)
            .AsTask()
            .WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
        await Task.Delay(500, cancellationToken);
        if (cancelCaller)
        {
            await caller.CancelAsync();
        }
        _ = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(7), cancellationToken));
        var ended = probe.IsCompleted;

        // Cleanup, closing the connection releases a probe that is still waiting
        connection.Close();
        _ = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(1), cancellationToken));

        // Assert
        _ = await Assert.That(ended).IsTrue();
    }
}
