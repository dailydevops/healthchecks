namespace NetEvolve.HealthChecks.Tests.Unit.Weaviate;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
using NetEvolve.HealthChecks.Weaviate;
using WeaviateClient = global::Weaviate.Client.WeaviateClient;
using WeaviateClientOptions = global::Weaviate.Client.DependencyInjection.WeaviateOptions;
using WeaviateRetryPolicy = global::Weaviate.Client.RetryPolicy;

[TestGroup(nameof(Weaviate))]
public sealed class WeaviateInitializationTests
{
    private const string ReadyPath = "/v1/.well-known/ready";
    private const string InitializationPath = "/v1/meta";

    // A client keeps a failed initialization, so it must not start before the server answers.
    [Test]
    public async Task CheckHealthAsync_WhenServerIsStarting_ShouldNotInitializeTheClient(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var isStarting = true;
        var requests = new ConcurrentQueue<string>();
        await using var server = await LocalHttpServer.StartAsync(
            context =>
            {
                requests.Enqueue(context.Request.Path);
                context.Response.StatusCode = Volatile.Read(ref isStarting)
                    ? StatusCodes.Status503ServiceUnavailable
                    : StatusCodes.Status200OK;
                return context.Response.WriteAsync("{}", context.RequestAborted);
            },
            cancellationToken
        );
        using var client = CreateClient(new Uri(server.GetAddress()).Port);
        await using var provider = CreateProvider(client);
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        var report = await service.CheckHealthAsync(cancellationToken);
        var requestsWhileStarting = requests.ToArray();
        Volatile.Write(ref isStarting, false);
        _ = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That(report.Entries["Test"].Description)
                .IsEqualTo("Test: The instance is not reachable or not ready.");
            _ = await Assert.That(requestsWhileStarting).IsEquivalentTo([ReadyPath]);
            _ = await Assert.That(requests).Contains(InitializationPath);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenServerIsUnreachable_ShouldNotInitializeTheClient(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = CreateClient(1);
        await using var provider = CreateProvider(client);
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        var report = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(report.Entries["Test"].Exception).IsNotNull();
            _ = await Assert
                .That(report.Entries["Test"].Exception!.StackTrace)
                .DoesNotContain("PerformInitializationAsync", StringComparison.Ordinal);
        }
    }

    private static WeaviateClient CreateClient(int port) =>
        new WeaviateClient(
            Options.Create(
                new WeaviateClientOptions
                {
                    RestEndpoint = "127.0.0.1",
                    RestPort = (ushort)port,
                    GrpcEndpoint = "127.0.0.1",
                    GrpcPort = (ushort)port,
                    RetryPolicy = WeaviateRetryPolicy.None,
                }
            )
        );

    private static ServiceProvider CreateProvider(WeaviateClient client)
    {
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(client)
            .AddHealthChecks()
            .AddWeaviate("Test", options => options.Timeout = 10_000);

        return services.BuildServiceProvider();
    }
}
