namespace NetEvolve.HealthChecks.Tests.Integration.Azure.AppConfiguration;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Data.AppConfiguration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.AppConfiguration;

[TestGroup($"{nameof(Azure)}.{nameof(AppConfiguration)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<AppConfigurationEmulator>(Shared = SharedType.PerClass)]
public sealed class AppConfigurationHealthCheckTests : HealthCheckTestBase
{
    private readonly AppConfigurationEmulator _container;

    public AppConfigurationHealthCheckTests(AppConfigurationEmulator container) => _container = container;

    [Test]
    public async Task AddAzureAppConfiguration_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddAzureAppConfiguration("TestContainerHealthy", options =>
                {
                    options.Key = AppConfigurationEmulator.Key;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<ConfigurationClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddAzureAppConfiguration_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddAzureAppConfiguration("TestContainerDegraded", options =>
                {
                    options.Key = AppConfigurationEmulator.Key;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<ConfigurationClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddAzureAppConfiguration_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureAppConfiguration("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.Key = AppConfigurationEmulator.Key;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<ConfigurationClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureAppConfiguration_UseConfiguration_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureAppConfiguration("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:AzureAppConfiguration:TestContainerHealthy:Key", AppConfigurationEmulator.Key },
                        { "HealthChecks:AzureAppConfiguration:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<ConfigurationClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureAppConfiguration_UseConfiguration_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureAppConfiguration("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:AzureAppConfiguration:TestContainerDegraded:Key",
                            AppConfigurationEmulator.Key
                        },
                        { "HealthChecks:AzureAppConfiguration:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<ConfigurationClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureAppConfiguration_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureAppConfiguration("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:AzureAppConfiguration:TestContainerWithKeyedServiceHealthy:Key",
                            AppConfigurationEmulator.Key
                        },
                        { "HealthChecks:AzureAppConfiguration:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:AzureAppConfiguration:TestContainerWithKeyedServiceHealthy:KeyedService",
                            "test-key"
                        },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<ConfigurationClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureAppConfiguration_UseOptions_WithLabel_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureAppConfiguration("TestContainerWithLabelHealthy", options =>
                {
                    options.Key = AppConfigurationEmulator.Key;
                    options.Timeout = 10000;
                    options.Label = AppConfigurationEmulator.Label;
                }),
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton<ConfigurationClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureAppConfiguration_UseOptions_WhenKeyDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
                healthChecks.AddAzureAppConfiguration("TestContainerWhenKeyDoesNotExistUnhealthy", options =>
                {
                    options.Key = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton<ConfigurationClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );
}
