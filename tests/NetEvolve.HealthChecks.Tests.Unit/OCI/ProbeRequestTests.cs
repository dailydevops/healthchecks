namespace NetEvolve.HealthChecks.Tests.Unit.OCI;

using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using Oci.Common.Model;
using Oci.Common.Retry;

[TestGroup(nameof(OCI))]
public sealed class ProbeRequestTests
{
    [Test]
    [Arguments("Functions")]
    [Arguments("KeyManagement")]
    [Arguments("NoSQL")]
    [Arguments("Notifications")]
    [Arguments("ObjectStorage")]
    [Arguments("Queue")]
    [Arguments("Secrets")]
    [Arguments("Streaming")]
    public async Task CheckHealthAsync_WhenCancelledAfterTimeout_CancelsRequest(
        string service,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        await using var provider = CreateProvider(service, listener, timeout: 50);
        using var probe = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var check = provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(probe.Token);
        using var connection = await listener
            .AcceptTcpClientAsync(cancellationToken)
            .AsTask()
            .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        await using var stream = connection.GetStream();
        _ = await stream.ReadAsync(new byte[16_384], cancellationToken);

        // The server never answers. The configured timeout elapses before the cancellation.
        await Task.Delay(200, cancellationToken);
        await probe.CancelAsync();

        // Assert
#pragma warning disable VSTHRD003 // The task is started by this test
        _ = await Assert.That(async () => await check).Throws<OperationCanceledException>();
#pragma warning restore VSTHRD003

        // The client closes the connection only if the request itself is canceled.
        using var closeTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        closeTimeout.CancelAfter(TimeSpan.FromSeconds(5));
        await WaitUntilClosedAsync(stream, closeTimeout.Token);
    }

    [Test]
    [Arguments("Functions")]
    [Arguments("KeyManagement")]
    [Arguments("NoSQL")]
    [Arguments("Notifications")]
    [Arguments("ObjectStorage")]
    [Arguments("Queue")]
    [Arguments("Secrets")]
    [Arguments("Streaming")]
    public async Task CheckHealthAsync_WhenClientHasRetryConfiguration_SendsOneRequest(
        string service,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
#pragma warning disable CA2025 // The task is awaited before the listener is disposed
        var server = AnswerAsync(listener, "503 Service Unavailable", TimeSpan.Zero, stop.Token);
#pragma warning restore CA2025
        await using var provider = CreateProvider(
            service,
            listener,
            timeout: 30_000,
            new RetryConfiguration { MaxAttempts = 2, GetNextDelayInSeconds = _ => 0.05 }
        );

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);
        await stop.CancelAsync();
        var requests = await server;

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(report.Entries["Test"].Exception).IsTypeOf<OciException>();
            _ = await Assert.That(requests).IsEqualTo(1);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenServerAnswersLate_ShouldReturnDegraded(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
#pragma warning disable CA2025 // The task is awaited before the listener is disposed
        var server = AnswerAsync(listener, "200 OK", TimeSpan.FromMilliseconds(500), stop.Token);
#pragma warning restore CA2025
        await using var provider = CreateProvider("ObjectStorage", listener, timeout: 50);

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);
        await stop.CancelAsync();
        _ = await server;

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Degraded);
    }

    private static ServiceProvider CreateProvider(
        string service,
        TcpListener listener,
        int timeout,
        RetryConfiguration? retry = null
    )
    {
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        OciHealthCheck.Add(services, service, listener, timeout, retry);

        return services.BuildServiceProvider();
    }

    private static async Task WaitUntilClosedAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            while (await stream.ReadAsync(new byte[16_384], cancellationToken) > 0) { }
        }
        catch (IOException)
        {
            // The client reset the connection.
        }
    }

    private static async Task<int> AnswerAsync(
        TcpListener listener,
        string status,
        TimeSpan delay,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string body = "{\"code\":\"Test\",\"message\":\"test\"}";
        var response = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {status}\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n{body}"
        );
        var requests = 0;

        while (true)
        {
            try
            {
                using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
                await using var stream = connection.GetStream();
                if (await stream.ReadAsync(new byte[16_384], cancellationToken) > 0)
                {
                    requests++;
                    await Task.Delay(delay, cancellationToken);
                    await stream.WriteAsync(response, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                return requests;
            }
        }
    }
}
