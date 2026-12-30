namespace NetEvolve.HealthChecks.Tests.Unit.Oracle;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Oracle;
using TUnit.Mocks;

[TestGroup(nameof(Oracle))]
public sealed class OracleOpenCancellationTests
{
    private const string TestName = "Test";

    [Test]
    public async Task CheckHealthAsync_WhenCancelledWhileOpening_ShouldEndBeforeConnectionTimeout(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var optionsMonitor = IOptionsMonitor<OracleOptions>.Mock();
        _ = optionsMonitor
            .Get(TestName)
            .Returns(
                new OracleOptions
                {
                    ConnectionString =
                        $"Data Source=127.0.0.1:{port}/TEST;User Id=test;Password=test;Pooling=false;Connection Timeout=60",
                }
            );
        var check = new OracleHealthCheck(optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var callerToken = caller.Token;

        // Act, the connection is accepted, but the listener never answers the connect packet
        var probe = Task.Run(() => check.CheckHealthAsync(context, callerToken), cancellationToken);
        using var connection = await listener
            .AcceptTcpClientAsync(cancellationToken)
            .AsTask()
            .WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
        await Task.Delay(500, cancellationToken);
        await caller.CancelAsync();
        _ = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(5), cancellationToken));
        var ended = probe.IsCompleted;

        // Cleanup, closing the connection releases a probe that is still waiting
        connection.Close();
        _ = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(1), cancellationToken));

        // Assert
        _ = await Assert.That(ended).IsTrue();
    }
}
