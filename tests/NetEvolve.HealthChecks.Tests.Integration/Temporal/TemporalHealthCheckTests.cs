namespace NetEvolve.HealthChecks.Tests.Integration.Temporal;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Temporal;
using Temporalio.Client;

[TestGroup(nameof(Temporal))]
[TestGroup("Z05TestGroup")]
[ClassDataSource<TemporalServer>(Shared = SharedType.PerClass)]
public sealed class TemporalHealthCheckTests : HealthCheckTestBase
{
    private readonly TemporalServer _container;

    public TemporalHealthCheckTests(TemporalServer container) => _container = container;

    [Test]
    public async Task AddTemporal_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddTemporal("TestContainerHealthy", options =>
                {
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<ITemporalClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddTemporal_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddTemporal("TestContainerDegraded", options =>
                {
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<ITemporalClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddTemporal_UseOptions_WithKeyedService_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddTemporal("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton<ITemporalClient>("test-key", (_, _) => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddTemporal_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddTemporal("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Temporal:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<ITemporalClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddTemporal_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddTemporal("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Temporal:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<ITemporalClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddTemporal_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddTemporal("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Temporal:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:Temporal:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<ITemporalClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );
}
