namespace NetEvolve.HealthChecks.Tests.Integration.Weaviate;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Weaviate.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Weaviate;

[TestGroup(nameof(Weaviate))]
[TestGroup("Z05TestGroup")]
[ClassDataSource<WeaviateDatabase>(Shared = SharedType.PerClass)]
public sealed class WeaviateHealthCheckTests : HealthCheckTestBase
{
    private readonly WeaviateDatabase _container;

    public WeaviateHealthCheckTests(WeaviateDatabase container) => _container = container;

    [Test]
    public async Task AddWeaviate_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddWeaviate("TestContainerHealthy", options =>
                {
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<WeaviateClient>(_ => _container.Client), cancellationToken: cancellationToken);

    [Test]
    public async Task AddWeaviate_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddWeaviate("TestContainerDegraded", options =>
                {
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<WeaviateClient>(_ => _container.Client), cancellationToken: cancellationToken);

    [Test]
    public async Task AddWeaviate_UseOptions_WithKeyedService_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddWeaviate("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton<WeaviateClient>("test-key", (_, _) => _container.Client), cancellationToken: cancellationToken);

    [Test]
    public async Task AddWeaviate_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddWeaviate("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Weaviate:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<WeaviateClient>(_ => _container.Client),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddWeaviate_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddWeaviate("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Weaviate:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<WeaviateClient>(_ => _container.Client),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddWeaviate_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddWeaviate("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Weaviate:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:Weaviate:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<WeaviateClient>("test-key", (_, _) => _container.Client),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddWeaviate_WhenServerStopped_Unhealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var stoppedDatabase = new WeaviateDatabase();
        await stoppedDatabase.InitializeAsync();
        await stoppedDatabase.StopAsync(cancellationToken);

        await RunAndVerify(
            healthChecks => healthChecks.AddWeaviate("TestContainerStopped", options => options.Timeout = 30_000),
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton(_ => stoppedDatabase.Client),
            cancellationToken: cancellationToken
        );
    }
}
