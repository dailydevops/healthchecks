namespace NetEvolve.HealthChecks.Tests.Integration.GCP.SecretManager;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Google.Cloud.SecretManager.V1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.SecretManager;

[TestGroup($"{nameof(GCP)}.{nameof(SecretManager)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<SecretManagerEmulator>(Shared = SharedType.PerClass)]
public sealed class SecretManagerHealthCheckTests : HealthCheckTestBase
{
    private readonly SecretManagerEmulator _container;

    public SecretManagerHealthCheckTests(SecretManagerEmulator container) => _container = container;

    [Test]
    public async Task AddSecretManager_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSecretManager("TestContainerHealthy", options =>
                {
                    options.ProjectId = _container.ProjectId;
                    options.SecretId = SecretManagerEmulator.SecretId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<SecretManagerServiceClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddSecretManager_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSecretManager("TestContainerDegraded", options =>
                {
                    options.ProjectId = _container.ProjectId;
                    options.SecretId = SecretManagerEmulator.SecretId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<SecretManagerServiceClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddSecretManager_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSecretManager("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.ProjectId = _container.ProjectId;
                    options.SecretId = SecretManagerEmulator.SecretId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<SecretManagerServiceClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSecretManager_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSecretManager("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:GCP:SecretManager:TestContainerHealthy:ProjectId", _container.ProjectId },
                        {
                            "HealthChecks:GCP:SecretManager:TestContainerHealthy:SecretId",
                            SecretManagerEmulator.SecretId
                        },
                        { "HealthChecks:GCP:SecretManager:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<SecretManagerServiceClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSecretManager_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSecretManager("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:GCP:SecretManager:TestContainerDegraded:ProjectId", _container.ProjectId },
                        {
                            "HealthChecks:GCP:SecretManager:TestContainerDegraded:SecretId",
                            SecretManagerEmulator.SecretId
                        },
                        { "HealthChecks:GCP:SecretManager:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<SecretManagerServiceClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSecretManager_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSecretManager("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:GCP:SecretManager:TestContainerWithKeyedServiceHealthy:ProjectId",
                            _container.ProjectId
                        },
                        {
                            "HealthChecks:GCP:SecretManager:TestContainerWithKeyedServiceHealthy:SecretId",
                            SecretManagerEmulator.SecretId
                        },
                        { "HealthChecks:GCP:SecretManager:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:GCP:SecretManager:TestContainerWithKeyedServiceHealthy:KeyedService",
                            "test-key"
                        },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<SecretManagerServiceClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSecretManager_UseOptions_WhenSecretDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSecretManager("TestContainerWhenSecretDoesNotExistUnhealthy", options =>
                {
                    options.ProjectId = _container.ProjectId;
                    options.SecretId = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<SecretManagerServiceClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );
}
