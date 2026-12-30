namespace NetEvolve.HealthChecks.Tests.Integration.OCI.Secrets;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Secrets;
using Oci.VaultService;

[TestGroup($"{nameof(OCI)}.{nameof(Secrets)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class SecretsHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public SecretsHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCISecrets_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCISecrets("TestContainerHealthy", options =>
                {
                    options.SecretId = _container.SecretId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<VaultsClient>(_ => _container.CreateClient(x => new VaultsClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCISecrets_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCISecrets("TestContainerDegraded", options =>
                {
                    options.SecretId = _container.SecretId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<VaultsClient>(_ => _container.CreateClient(x => new VaultsClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCISecrets_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCISecrets("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.SecretId = _container.SecretId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton<VaultsClient>("test-key", (_, _) => _container.CreateClient(x => new VaultsClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCISecrets_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCISecrets("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Secrets:TestContainerHealthy:SecretId", _container.SecretId },
                        { "HealthChecks:OCI:Secrets:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<VaultsClient>(_ => _container.CreateClient(x => new VaultsClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCISecrets_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCISecrets("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Secrets:TestContainerDegraded:SecretId", _container.SecretId },
                        { "HealthChecks:OCI:Secrets:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<VaultsClient>(_ => _container.CreateClient(x => new VaultsClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCISecrets_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCISecrets("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:Secrets:TestContainerWithKeyedServiceHealthy:SecretId",
                            _container.SecretId
                        },
                        { "HealthChecks:OCI:Secrets:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:OCI:Secrets:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<VaultsClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new VaultsClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCISecrets_UseOptions_WhenSecretDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCISecrets("TestContainerWhenSecretDoesNotExistUnhealthy", options =>
                {
                    options.SecretId = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<VaultsClient>(_ => _container.CreateClient(x => new VaultsClient(x))),
            cancellationToken: cancellationToken
        );
}
