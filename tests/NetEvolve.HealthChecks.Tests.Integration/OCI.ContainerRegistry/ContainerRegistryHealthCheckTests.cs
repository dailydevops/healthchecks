namespace NetEvolve.HealthChecks.Tests.Integration.OCI.ContainerRegistry;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.ContainerRegistry;
using Oci.ArtifactsService;

[TestGroup($"{nameof(OCI)}.{nameof(ContainerRegistry)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class ContainerRegistryHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public ContainerRegistryHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCIContainerRegistry_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIContainerRegistry("TestContainerHealthy", options =>
                {
                    options.RepositoryId = _container.RepositoryId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<ArtifactsClient>(_ => _container.CreateClient(x => new ArtifactsClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIContainerRegistry_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIContainerRegistry("TestContainerDegraded", options =>
                {
                    options.RepositoryId = _container.RepositoryId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<ArtifactsClient>(_ => _container.CreateClient(x => new ArtifactsClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIContainerRegistry_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIContainerRegistry("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.RepositoryId = _container.RepositoryId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<ArtifactsClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new ArtifactsClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIContainerRegistry_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIContainerRegistry("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:ContainerRegistry:TestContainerHealthy:RepositoryId",
                            _container.RepositoryId
                        },
                        { "HealthChecks:OCI:ContainerRegistry:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<ArtifactsClient>(_ => _container.CreateClient(x => new ArtifactsClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIContainerRegistry_UseConfiguration_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIContainerRegistry("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:ContainerRegistry:TestContainerDegraded:RepositoryId",
                            _container.RepositoryId
                        },
                        { "HealthChecks:OCI:ContainerRegistry:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<ArtifactsClient>(_ => _container.CreateClient(x => new ArtifactsClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIContainerRegistry_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIContainerRegistry("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:ContainerRegistry:TestContainerWithKeyedServiceHealthy:RepositoryId",
                            _container.RepositoryId
                        },
                        { "HealthChecks:OCI:ContainerRegistry:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:OCI:ContainerRegistry:TestContainerWithKeyedServiceHealthy:KeyedService",
                            "test-key"
                        },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<ArtifactsClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new ArtifactsClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIContainerRegistry_UseOptions_WhenUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIContainerRegistry("TestContainerUnknownUnhealthy", options =>
                {
                    options.RepositoryId = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<ArtifactsClient>(_ => _container.CreateClient(x => new ArtifactsClient(x))),
            cancellationToken: cancellationToken
        );
}
