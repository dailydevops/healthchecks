namespace NetEvolve.HealthChecks.Tests.Unit.Garnet;

using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using global::Garnet.client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Garnet;

[TestGroup(nameof(Garnet))]
public sealed class GarnetReconnectTests
{
    private const string TestName = "Test";

    [Test]
    [Timeout(30_000)]
    public async Task CheckHealthAsync_WhenConnectionWasLost_ShouldRecoverWithNextProbe(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        await using var server = new PingServer(pingsPerConnection: 1);
        using var client = new GarnetClient(server.EndPoint);
        await using var serviceProvider = CreateServiceProvider(client, server.EndPoint);
        using var check = CreateCheck(serviceProvider);

        for (var i = 0; i < 4; i++)
        {
            // Act
            // Without a limit a failing probe does not end, because its ping is never completed.
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(TimeSpan.FromSeconds(5));
            var result = await check.CheckHealthAsync(CreateContext(check), limit.Token);

            // Assert
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Healthy);

            while (client.IsConnected)
            {
                await Task.Delay(20, cancellationToken);
            }
        }
    }

    [Test]
    [Timeout(30_000)]
    public async Task CheckHealthAsync_WhenProbesShareClient_ShouldConnectOnce(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        await using var server = new PingServer(pingsPerConnection: int.MaxValue);
        using var client = new GarnetClient(server.EndPoint);
        await using var serviceProvider = CreateServiceProvider(client, server.EndPoint);
        using var check = CreateCheck(serviceProvider);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(10));

        // Act
        var results = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => check.CheckHealthAsync(CreateContext(check), limit.Token))
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(results.All(result => result.Status == HealthStatus.Healthy)).IsTrue();
            _ = await Assert.That(server.Connections).IsEqualTo(1);
        }
    }

    [Test]
    [Timeout(30_000)]
    public async Task CheckHealthAsync_WhenCreatedClientIsDisposed_ShouldReplaceIt(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        await using var server = new PingServer(pingsPerConnection: int.MaxValue);
        await using var serviceProvider = CreateServiceProvider(client: null, server.EndPoint);
        using var check = CreateCheck(serviceProvider);

        // Act
        var before = await check.CheckHealthAsync(CreateContext(check), cancellationToken);

        // The client disposes itself on some connection errors, which cannot be triggered from here.
        var clients =
            (ConcurrentDictionary<string, GarnetClient>)
                typeof(GarnetHealthCheck)
                    .GetField("_clients", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(check)!;
        clients[TestName].Dispose();
        var after = await check.CheckHealthAsync(CreateContext(check), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(before.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(after.Status).IsEqualTo(HealthStatus.Healthy);
        }
    }

    private static ServiceProvider CreateServiceProvider(GarnetClient? client, IPEndPoint endPoint)
    {
        var services = new ServiceCollection();
        if (client is not null)
        {
            _ = services.AddSingleton(client);
        }

        _ = services.Configure<GarnetOptions>(TestName, options =>
        {
            options.Mode = client is null ? ConnectionHandleMode.Create : ConnectionHandleMode.ServiceProvider;
            options.Hostname = endPoint.Address.ToString();
            options.Port = endPoint.Port;
            options.Timeout = 10_000;
        });
        return services.BuildServiceProvider();
    }

    private static GarnetHealthCheck CreateCheck(ServiceProvider serviceProvider) =>
        new GarnetHealthCheck(serviceProvider, serviceProvider.GetRequiredService<IOptionsMonitor<GarnetOptions>>());

    private static HealthCheckContext CreateContext(IHealthCheck check) =>
        new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };

    /// <summary>
    /// Answers the given number of pings per connection and closes the connection afterwards.
    /// </summary>
    private sealed class PingServer : IAsyncDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly ConcurrentBag<Task> _connections = [];
        private readonly int _pingsPerConnection;
        private readonly Task _loop;

        public PingServer(int pingsPerConnection)
        {
            _pingsPerConnection = pingsPerConnection;
            _listener.Start();
            EndPoint = (IPEndPoint)_listener.LocalEndpoint;
            _loop = AcceptAsync();
        }

        public IPEndPoint EndPoint { get; }

        public int Connections => _connections.Count;

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
#pragma warning disable VSTHRD003 // The constructor of this instance started the task
            await _loop;
#pragma warning restore VSTHRD003
            await Task.WhenAll(_connections);
            _listener.Dispose();
            _stop.Dispose();
        }

        private async Task AcceptAsync()
        {
            try
            {
                while (true)
                {
                    _connections.Add(ServeAsync(await _listener.AcceptTcpClientAsync(_stop.Token)));
                }
            }
            catch (OperationCanceledException)
            {
                // The server is stopping.
            }
        }

        private async Task ServeAsync(TcpClient connection)
        {
            using (connection)
            {
                try
                {
                    var stream = connection.GetStream();
                    var buffer = new byte[1024];
                    var remaining = _pingsPerConnection;
                    int read;

                    while (remaining > 0 && (read = await stream.ReadAsync(buffer, _stop.Token)) > 0)
                    {
                        // Concurrent probes can send several pings in one packet.
                        var pings = Encoding.ASCII.GetString(buffer, 0, read).Split("PING").Length - 1;
                        remaining -= pings;

                        for (var i = 0; i < pings; i++)
                        {
                            await stream.WriteAsync("+PONG\r\n"u8.ToArray(), _stop.Token);
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException or OperationCanceledException)
                {
                    // The client closed the connection, or the server is stopping.
                }
            }
        }
    }
}
