namespace NetEvolve.HealthChecks.Tests.Unit.SqlServer.Legacy;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SqlServer.Legacy;
using TUnit.Mocks;

[TestGroup($"{nameof(SqlServer)}.{nameof(Legacy)}")]
public sealed class SqlServerLegacyOpenCancellationTests
{
    private const string TestName = "Test";

    [Test]
    public async Task CheckHealthAsync_WhenCancelledWhileOpening_ShouldEndBeforeConnectTimeout(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // The operating system accepts the connection, but nobody ever answers the client.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var optionsMonitor = IOptionsMonitor<SqlServerLegacyOptions>.Mock();
        _ = optionsMonitor
            .Get(TestName)
            .Returns(
                new SqlServerLegacyOptions
                {
                    ConnectionString = $"Server=tcp:127.0.0.1,{port};User ID=test;Connect Timeout=10",
                    Timeout = Timeout.Infinite,
                }
            );
        var check = new SqlServerLegacyHealthCheck(optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var callerToken = caller.Token;

        // Act
        async Task Act()
        {
            var probe = check.CheckHealthAsync(context, callerToken);
            await Task.Delay(500, cancellationToken);
            await caller.CancelAsync();
            _ = await probe.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        }

        // Assert
        _ = await Assert.That(Act).Throws<OperationCanceledException>();
    }
}
