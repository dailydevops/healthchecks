namespace NetEvolve.HealthChecks.Tests.Unit.Elasticsearch;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Elasticsearch;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup(nameof(Elasticsearch))]
public sealed class ElasticsearchResponseTests
{
    [Test]
    [Arguments(StatusCodes.Status200OK, HealthStatus.Healthy)]
    [Arguments(StatusCodes.Status404NotFound, HealthStatus.Unhealthy)]
    [Arguments(StatusCodes.Status503ServiceUnavailable, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenServerAnswers_ShouldRequireSuccessStatusCode(
        int statusCode,
        HealthStatus expectedStatus,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var server = await LocalHttpServer.StartAsync(
            context =>
            {
                context.Response.StatusCode = statusCode;
                context.Response.Headers["X-Elastic-Product"] = "Elasticsearch";
                return Task.CompletedTask;
            },
            cancellationToken
        );
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddHealthChecks()
            .AddElasticsearch("Test", options =>
            {
                options.Mode = ElasticsearchClientCreationMode.UsernameAndPassword;
                options.ConnectionStrings.Add(server.GetAddress());
                options.Timeout = 10_000;
            });
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(expectedStatus);
    }
}
