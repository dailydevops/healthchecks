namespace NetEvolve.HealthChecks.Tests.Unit.Garnet;

using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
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
public sealed class GarnetConnectTimeoutTests
{
    private const string TestName = "Test";

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenConnectIsSlow_ShouldReturnDegraded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        // With a client name, ConnectAsync also waits for the answer to a CLIENT command. The server delays it.
        await using var server = new SlowHandshakeServer(TimeSpan.FromSeconds(3));
        using var client = new GarnetClient(server.EndPoint, clientName: "health-probe");
        var services = new ServiceCollection();
        _ = services.AddSingleton(client);
        _ = services.Configure<GarnetOptions>(TestName, options => options.Timeout = 1000);
        await using var serviceProvider = services.BuildServiceProvider();
        using var check = new GarnetHealthCheck(
            serviceProvider,
            serviceProvider.GetRequiredService<IOptionsMonitor<GarnetOptions>>()
        );

        // Act
        var result = await check.CheckHealthAsync(CreateContext(check), cancellationToken);

        // Assert
        _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Degraded);
    }

    private static HealthCheckContext CreateContext(IHealthCheck check) =>
        new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };

    /// <summary>
    /// Delays the first answer and responds to every further command immediately.
    /// </summary>
    private sealed class SlowHandshakeServer : IAsyncDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly TimeSpan _delay;
        private readonly Task _loop;

        public SlowHandshakeServer(TimeSpan delay)
        {
            _delay = delay;
            _listener.Start();
            EndPoint = (IPEndPoint)_listener.LocalEndpoint;
            _loop = RunAsync();
        }

        public IPEndPoint EndPoint { get; }

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
#pragma warning disable VSTHRD003 // The constructor of this instance started the task
            await _loop;
#pragma warning restore VSTHRD003
            _listener.Dispose();
            _stop.Dispose();
        }

        private async Task RunAsync()
        {
            try
            {
                using var connection = await _listener.AcceptTcpClientAsync(_stop.Token);
                var stream = connection.GetStream();
                var buffer = new byte[1024];
                var isFirst = true;
                int read;

                // The client sends one command at a time and waits for its answer.
                while ((read = await stream.ReadAsync(buffer, _stop.Token)) > 0)
                {
                    if (isFirst)
                    {
                        isFirst = false;
                        await Task.Delay(_delay, _stop.Token);
                    }

                    var isPing = Encoding.ASCII.GetString(buffer, 0, read).Contains("PING", StringComparison.Ordinal);
                    await stream.WriteAsync(isPing ? "+PONG\r\n"u8.ToArray() : "+OK\r\n"u8.ToArray(), _stop.Token);
                }
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException)
            {
                // The client closed the connection, or the server is stopping.
            }
        }
    }
}
