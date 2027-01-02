namespace NetEvolve.HealthChecks.Tests.Integration.GCP.ArtifactRegistry;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Google.Cloud.ArtifactRegistry.V1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.ArtifactRegistry;

[TestGroup($"{nameof(GCP)}.{nameof(ArtifactRegistry)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<ArtifactRegistryEmulator>(Shared = SharedType.PerClass)]
public sealed class ArtifactRegistryHealthCheckTests : HealthCheckTestBase
{
    private readonly ArtifactRegistryEmulator _container;

    public ArtifactRegistryHealthCheckTests(ArtifactRegistryEmulator container) => _container = container;

    [Test]
    public async Task AddArtifactRegistry_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddArtifactRegistry("TestContainerHealthy", options =>
                {
                    options.ProjectId = _container.ProjectId;
                    options.RepositoryId = ArtifactRegistryEmulator.RepositoryId;
                    options.Location = ArtifactRegistryEmulator.Location;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<ArtifactRegistryClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddArtifactRegistry_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddArtifactRegistry("TestContainerDegraded", options =>
                {
                    options.ProjectId = _container.ProjectId;
                    options.RepositoryId = ArtifactRegistryEmulator.RepositoryId;
                    options.Location = ArtifactRegistryEmulator.Location;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<ArtifactRegistryClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddArtifactRegistry_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddArtifactRegistry("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.ProjectId = _container.ProjectId;
                    options.RepositoryId = ArtifactRegistryEmulator.RepositoryId;
                    options.Location = ArtifactRegistryEmulator.Location;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<ArtifactRegistryClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddArtifactRegistry_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddArtifactRegistry("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:GCP:ArtifactRegistry:TestContainerHealthy:ProjectId", _container.ProjectId },
                        {
                            "HealthChecks:GCP:ArtifactRegistry:TestContainerHealthy:RepositoryId",
                            ArtifactRegistryEmulator.RepositoryId
                        },
                        {
                            "HealthChecks:GCP:ArtifactRegistry:TestContainerHealthy:Location",
                            ArtifactRegistryEmulator.Location
                        },
                        { "HealthChecks:GCP:ArtifactRegistry:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<ArtifactRegistryClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddArtifactRegistry_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddArtifactRegistry("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:GCP:ArtifactRegistry:TestContainerDegraded:ProjectId", _container.ProjectId },
                        {
                            "HealthChecks:GCP:ArtifactRegistry:TestContainerDegraded:RepositoryId",
                            ArtifactRegistryEmulator.RepositoryId
                        },
                        {
                            "HealthChecks:GCP:ArtifactRegistry:TestContainerDegraded:Location",
                            ArtifactRegistryEmulator.Location
                        },
                        { "HealthChecks:GCP:ArtifactRegistry:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<ArtifactRegistryClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddArtifactRegistry_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddArtifactRegistry("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:GCP:ArtifactRegistry:TestContainerWithKeyedServiceHealthy:ProjectId",
                            _container.ProjectId
                        },
                        {
                            "HealthChecks:GCP:ArtifactRegistry:TestContainerWithKeyedServiceHealthy:RepositoryId",
                            ArtifactRegistryEmulator.RepositoryId
                        },
                        {
                            "HealthChecks:GCP:ArtifactRegistry:TestContainerWithKeyedServiceHealthy:Location",
                            ArtifactRegistryEmulator.Location
                        },
                        { "HealthChecks:GCP:ArtifactRegistry:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:GCP:ArtifactRegistry:TestContainerWithKeyedServiceHealthy:KeyedService",
                            "test-key"
                        },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<ArtifactRegistryClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddArtifactRegistry_UseOptions_WhenUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddArtifactRegistry("TestContainerUnknownUnhealthy", options =>
                {
                    options.ProjectId = _container.ProjectId;
                    options.RepositoryId = "invalid";
                    options.Location = ArtifactRegistryEmulator.Location;
                    options.Timeout = 10000;
                }), HealthStatus.Unhealthy, serviceBuilder: services => services.AddSingleton<ArtifactRegistryClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);
}
