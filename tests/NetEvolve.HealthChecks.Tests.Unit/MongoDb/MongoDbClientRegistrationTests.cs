namespace NetEvolve.HealthChecks.Tests.Unit.MongoDb;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.MongoDb;

[TestGroup(nameof(MongoDb))]
public sealed class MongoDbClientRegistrationTests
{
    [Test]
    [Arguments(null)]
    [Arguments("test-key")]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenClientIsRegisteredAsInterface_ReturnsHealthy(
        string? keyedService,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        using var client = new MongoClient("mongodb://127.0.0.1:1");

        var services = new ServiceCollection();
        _ = keyedService is null
            ? services.AddSingleton<IMongoClient>(client)
            : services.AddKeyedSingleton<IMongoClient>(keyedService, client);
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddHealthChecks()
            .AddMongoDb("Test", options =>
            {
                options.KeyedService = keyedService;
                options.Timeout = 10_000;
                options.CommandAsync = (_, _) => Task.FromResult(true);
            });
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Entries["Test"].Exception).IsNull();
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
        }
    }
}
