namespace NetEvolve.HealthChecks.Tests.Unit.Redis;

using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Redis;

[TestGroup(nameof(Redis))]
public sealed class RedisConnectTests
{
    private const string TestName = "Test";

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenCancelledDuringConnect_ShouldStopWaiting(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        // The operating system accepts the connection, but nobody ever answers the handshake.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var services = new ServiceCollection();
        _ = services.Configure<RedisOptions>(TestName, options =>
        {
            options.ConnectionString =
                $"127.0.0.1:{port},abortConnect=true,connectRetry=0,connectTimeout=8000,asyncTimeout=8000";
            options.Mode = ConnectionHandleMode.Create;
        });
        await using var serviceProvider = services.BuildServiceProvider();
        using var check = new RedisHealthCheck(
            serviceProvider,
            serviceProvider.GetRequiredService<IOptionsMonitor<RedisOptions>>()
        );
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var connections = (IDictionary)
            typeof(RedisHealthCheck)
                .GetField("_connections", BindingFlags.Instance | BindingFlags.NonPublic)!
                .GetValue(check)!;

        // Act
        var probe = check.CheckHealthAsync(CreateContext(check), caller.Token);
        while (connections.Count == 0)
        {
            await Task.Delay(10, cancellationToken);
        }
        await caller.CancelAsync();
        var first = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(3), cancellationToken));
        var stoppedWaiting = ReferenceEquals(first, probe);
        var sharedConnects = connections.Count;

        // Cleanup, ends at the latest with the connect timeout of the client
        _ = await Assert
            .That(async () => await probe.WaitAsync(cancellationToken))
            .Throws<OperationCanceledException>();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(stoppedWaiting).IsTrue();
            _ = await Assert.That(sharedConnects).IsEqualTo(1);
        }
    }

    private static HealthCheckContext CreateContext(IHealthCheck check) =>
        new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };
}
