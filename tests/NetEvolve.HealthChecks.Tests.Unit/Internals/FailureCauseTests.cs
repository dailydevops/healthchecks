namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::InfluxDB.Client;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.HealthChecks.Elasticsearch;
using NetEvolve.HealthChecks.InfluxDB;
using NetEvolve.HealthChecks.Meilisearch;
using NetEvolve.HealthChecks.OpenSearch;

public sealed class FailureCauseTests
{
    // Nothing listens on this port.
    private const string UnusedAddress = "http://127.0.0.1:1";

    [Test]
    [Arguments("Elasticsearch")]
    [Arguments("Meilisearch")]
    [Arguments("OpenSearch")]
    public async Task CheckHealthAsync_WhenConnectionIsRefused_ShouldReportTheException(
        string package,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Act
        var entry = await CheckAsync(package, UnusedAddress, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsNotNull();
        }
    }

    [Test]
    [Arguments("Elasticsearch", StatusCodes.Status404NotFound)]
    [Arguments("Elasticsearch", StatusCodes.Status503ServiceUnavailable)]
    [Arguments("OpenSearch", StatusCodes.Status404NotFound)]
    [Arguments("OpenSearch", StatusCodes.Status503ServiceUnavailable)]
    public async Task CheckHealthAsync_WhenServerAnswersWithAnError_ShouldReportTheStatusCode(
        string package,
        int statusCode,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var server = await LocalHttpServer.StartAsync(
            context =>
            {
                context.Response.StatusCode = statusCode;
                return Task.CompletedTask;
            },
            cancellationToken
        );

        // Act
        var entry = await CheckAsync(package, server.GetAddress(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception?.Message).Contains($"{statusCode}", StringComparison.Ordinal);
        }
    }

    [Test]
    [Arguments("available", HealthStatus.Healthy)]
    [Arguments("unavailable", HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenMeilisearchAnswers_ShouldEvaluateItsStatus(
        string status,
        HealthStatus expectedStatus,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var server = await LocalHttpServer.StartAsync(
            context => context.Response.WriteAsJsonAsync(new { status }, context.RequestAborted),
            cancellationToken
        );

        // Act
        var entry = await CheckAsync("Meilisearch", server.GetAddress(), cancellationToken);

        // Assert
        _ = await Assert.That(entry.Status).IsEqualTo(expectedStatus);
    }

    [Test]
    public async Task CheckHealthAsync_WhenInfluxDBIsUnreachable_ShouldNotClaimAnAnswer(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Act
        var entry = await CheckAsync("InfluxDB", UnusedAddress, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That(entry.Description)
                .IsEqualTo("Test: The InfluxDB instance is not reachable or not healthy.");
        }
    }

    private static async Task<HealthReportEntry> CheckAsync(
        string package,
        string address,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var services = new ServiceCollection();
        var healthChecks = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<IInfluxDBClient>(_ => new InfluxDBClient(address))
            .AddHealthChecks();
        _ = package switch
        {
            "Elasticsearch" => healthChecks.AddElasticsearch("Test", options =>
            {
                options.Mode = ElasticsearchClientCreationMode.UsernameAndPassword;
                options.ConnectionStrings.Add(address);
                options.Timeout = 10_000;
            }),
            "InfluxDB" => healthChecks.AddInfluxDB("Test", options => options.Timeout = 10_000),
            "Meilisearch" => healthChecks.AddMeilisearch("Test", options =>
            {
                options.Mode = MeilisearchClientCreationMode.Internal;
                options.Host = address;
                options.Timeout = 10_000;
            }),
            "OpenSearch" => healthChecks.AddOpenSearch("Test", options =>
            {
                options.Mode = OpenSearchClientCreationMode.UsernameAndPassword;
                options.ConnectionStrings.Add(address);
                options.Timeout = 10_000;
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(package), package, "Unknown package."),
        };
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        return report.Entries["Test"];
    }
}
