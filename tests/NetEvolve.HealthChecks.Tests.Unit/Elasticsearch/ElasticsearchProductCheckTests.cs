namespace NetEvolve.HealthChecks.Tests.Unit.Elasticsearch;

using System;
using System.Threading;
using System.Threading.Tasks;
using Elastic.Clients.Elasticsearch;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Elasticsearch;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
using HealthStatus = Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus;

[TestGroup(nameof(Elasticsearch))]
public sealed class ElasticsearchProductCheckTests
{
    [Test]
    [Arguments(ElasticsearchClientCreationMode.UsernameAndPassword, HealthStatus.Healthy)]
    [Arguments(ElasticsearchClientCreationMode.ServiceProvider, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenMaintenancePageIsReplacedByElasticsearch_ShouldReplaceOnlyItsOwnClient(
        ElasticsearchClientCreationMode mode,
        HealthStatus expectedStatus,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var isMaintenance = true;
        await using var server = await LocalHttpServer.StartAsync(
            context =>
            {
                // Without the header, the 200 response does not come from Elasticsearch.
                if (!Volatile.Read(ref isMaintenance))
                {
                    context.Response.Headers["X-Elastic-Product"] = "Elasticsearch";
                }

                return Task.CompletedTask;
            },
            cancellationToken
        );

        using var settings = new ElasticsearchClientSettings(new Uri(server.GetAddress()));
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(new ElasticsearchClient(settings))
            .AddHealthChecks()
            .AddElasticsearch("Test", options =>
            {
                options.Mode = mode;
                options.ConnectionStrings.Add(server.GetAddress());
                options.Timeout = 10_000;
            });
        await using var provider = services.BuildServiceProvider();
        var healthCheckService = provider.GetRequiredService<HealthCheckService>();

        // Act
        var duringMaintenance = await healthCheckService.CheckHealthAsync(cancellationToken);
        Volatile.Write(ref isMaintenance, false);
        var afterMaintenance = await healthCheckService.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(duringMaintenance.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(afterMaintenance.Status).IsEqualTo(expectedStatus);
        }
    }
}
