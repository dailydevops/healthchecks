namespace NetEvolve.HealthChecks.Tests.Integration.Vault;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Vault;
using VaultSharp;

[TestGroup(nameof(Vault))]
[TestGroup("Z05TestGroup")]
[ClassDataSource<VaultDatabase>(Shared = SharedType.PerClass)]
public sealed class VaultHealthCheckTests : HealthCheckTestBase
{
    private readonly VaultDatabase _container;

    public VaultHealthCheckTests(VaultDatabase container) => _container = container;

    [Test]
    public async Task AddVault_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddVault("TestContainerHealthy", options =>
                {
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<IVaultClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddVault_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddVault("TestContainerDegraded", options =>
                {
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<IVaultClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddVault_UseOptions_WithKeyedService_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddVault("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton<IVaultClient>("test-key", (_, _) => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddVault_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddVault("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Vault:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<IVaultClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddVault_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddVault("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Vault:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<IVaultClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddVault_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddVault("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Vault:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:Vault:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<IVaultClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddVault_WhenServerSealed_Unhealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var sealedDatabase = new VaultDatabase();
        await sealedDatabase.InitializeAsync();
        await sealedDatabase.CreateClient().V1.System.SealAsync();

        await RunAndVerify(
            healthChecks => healthChecks.AddVault("TestContainerSealed", options => options.Timeout = 10000),
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton<IVaultClient>(_ => sealedDatabase.CreateClient()),
            cancellationToken: cancellationToken
        );
    }
}
