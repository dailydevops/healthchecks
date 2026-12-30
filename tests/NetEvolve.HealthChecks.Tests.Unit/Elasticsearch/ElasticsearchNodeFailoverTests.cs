namespace NetEvolve.HealthChecks.Tests.Unit.Elasticsearch;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Elasticsearch;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup(nameof(Elasticsearch))]
public sealed class ElasticsearchNodeFailoverTests
{
    [Test]
    [Timeout(30_000)]
    public async Task CheckHealthAsync_WhenOneOfTwoNodesHangs_ShouldUseTheOtherNode(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var hangingNode = StartHangingNode();
        await using var healthyNode = await LocalHttpServer.StartAsync(
            context =>
            {
                context.Response.Headers["X-Elastic-Product"] = "Elasticsearch";
                return Task.CompletedTask;
            },
            cancellationToken
        );
        await using var provider = CreateProvider(100, GetAddress(hangingNode), healthyNode.GetAddress());
        var healthCheckService = provider.GetRequiredService<HealthCheckService>();

        // The pool rotates its first node, so one of two probes starts with the hanging node.
        for (var probe = 0; probe < 2; probe++)
        {
            using var probeLimit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            probeLimit.CancelAfter(TimeSpan.FromSeconds(8));

            // Act
            var report = await healthCheckService.CheckHealthAsync(probeLimit.Token);

            // Assert
            _ = await Assert.That(report.Status).IsNotEqualTo(HealthStatus.Unhealthy);
        }
    }

    [Test]
    [Timeout(30_000)]
    public async Task CheckHealthAsync_WhenNodeStopsAnswering_ShouldUseTheOtherNode(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var isHanging = false;
        await using var firstNode = await LocalHttpServer.StartAsync(
            context =>
            {
                context.Response.Headers["X-Elastic-Product"] = "Elasticsearch";
                return Volatile.Read(ref isHanging)
                    ? Task.Delay(Timeout.Infinite, context.RequestAborted)
                    : Task.CompletedTask;
            },
            cancellationToken
        );
        await using var secondNode = await LocalHttpServer.StartAsync(
            context =>
            {
                context.Response.Headers["X-Elastic-Product"] = "Elasticsearch";
                return Task.CompletedTask;
            },
            cancellationToken
        );
        await using var provider = CreateProvider(100, firstNode.GetAddress(), secondNode.GetAddress());
        var healthCheckService = provider.GetRequiredService<HealthCheckService>();

        // The first two probes use both nodes, so the client knows them as alive.
        for (var probe = 0; probe < 4; probe++)
        {
            Volatile.Write(ref isHanging, probe >= 2);

            // Act
            var report = await healthCheckService.CheckHealthAsync(cancellationToken);

            // Assert
            _ = await Assert.That(report.Status).IsNotEqualTo(HealthStatus.Unhealthy);
        }
    }

    [Test]
    [Timeout(30_000)]
    public async Task CheckHealthAsync_WhenAllNodesHang_ShouldReturnUnhealthy(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var firstNode = StartHangingNode();
        using var secondNode = StartHangingNode();
        await using var provider = CreateProvider(100, GetAddress(firstNode), GetAddress(secondNode));

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Unhealthy);
    }

    // The operating system completes the TCP handshake, but nobody ever reads or answers the request.
    private static TcpListener StartHangingNode()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return listener;
    }

    private static string GetAddress(TcpListener listener) => $"http://{listener.LocalEndpoint}";

    private static ServiceProvider CreateProvider(int timeout, params string[] nodes)
    {
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddHealthChecks()
            .AddElasticsearch("Test", options =>
            {
                options.Mode = ElasticsearchClientCreationMode.UsernameAndPassword;
                options.Timeout = timeout;

                foreach (var node in nodes)
                {
                    options.ConnectionStrings.Add(node);
                }
            });

        return services.BuildServiceProvider();
    }
}
