namespace NetEvolve.HealthChecks.Tests.Unit.MongoDb;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;
using MongoDB.Driver.Core.Events;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.MongoDb;

[TestGroup(nameof(MongoDb))]
public sealed class MongoDbReadPreferenceTests
{
    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenClientPrefersSecondaries_SelectsServerWithThatPreference(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        var selectors = new ConcurrentQueue<string?>();

        // No server is needed, the driver publishes the requested selector before it waits for a match.
        var settings = MongoClientSettings.FromConnectionString(
            "mongodb://127.0.0.1:1/?replicaSet=rs0&readPreference=secondaryPreferred&serverSelectionTimeoutMS=500"
        );
        settings.ClusterConfigurator = builder =>
            builder.Subscribe<ClusterSelectingServerEvent>(e => selectors.Enqueue(e.ServerSelector.ToString()));
        using var client = new MongoClient(settings);

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(client)
            .AddHealthChecks()
            .AddMongoDb("Test", options => options.Timeout = 10_000);
        await using var provider = services.BuildServiceProvider();

        // Act
        _ = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert
            .That(string.Join(Environment.NewLine, selectors))
            .Contains("Mode : SecondaryPreferred", StringComparison.Ordinal);
    }
}
