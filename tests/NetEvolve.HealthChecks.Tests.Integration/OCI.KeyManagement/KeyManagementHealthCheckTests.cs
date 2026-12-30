namespace NetEvolve.HealthChecks.Tests.Integration.OCI.KeyManagement;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.KeyManagement;
using Oci.KeymanagementService;

[TestGroup($"{nameof(OCI)}.{nameof(KeyManagement)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class KeyManagementHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public KeyManagementHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCIKeyManagement_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIKeyManagement("TestContainerHealthy", options =>
                {
                    options.KeyId = _container.KeyId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<KmsManagementClient>(_ => _container.CreateClient(x => new KmsManagementClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIKeyManagement_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIKeyManagement("TestContainerDegraded", options =>
                {
                    options.KeyId = _container.KeyId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<KmsManagementClient>(_ => _container.CreateClient(x => new KmsManagementClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIKeyManagement_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIKeyManagement("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.KeyId = _container.KeyId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<KmsManagementClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new KmsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIKeyManagement_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIKeyManagement("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:KeyManagement:TestContainerHealthy:KeyId", _container.KeyId },
                        { "HealthChecks:OCI:KeyManagement:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<KmsManagementClient>(_ =>
                    _container.CreateClient(x => new KmsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIKeyManagement_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIKeyManagement("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:KeyManagement:TestContainerDegraded:KeyId", _container.KeyId },
                        { "HealthChecks:OCI:KeyManagement:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<KmsManagementClient>(_ =>
                    _container.CreateClient(x => new KmsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIKeyManagement_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIKeyManagement("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:KeyManagement:TestContainerWithKeyedServiceHealthy:KeyId",
                            _container.KeyId
                        },
                        { "HealthChecks:OCI:KeyManagement:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:OCI:KeyManagement:TestContainerWithKeyedServiceHealthy:KeyedService",
                            "test-key"
                        },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<KmsManagementClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new KmsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIKeyManagement_UseOptions_WhenKeyDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIKeyManagement("TestContainerWhenKeyDoesNotExistUnhealthy", options =>
                {
                    options.KeyId = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<KmsManagementClient>(_ =>
                    _container.CreateClient(x => new KmsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIKeyManagement_UseOptions_WhenKeyIsDisabled_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIKeyManagement("TestContainerWhenKeyIsDisabledUnhealthy", options =>
                {
                    options.KeyId = _container.DisabledKeyId;
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<KmsManagementClient>(_ =>
                    _container.CreateClient(x => new KmsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );
}
