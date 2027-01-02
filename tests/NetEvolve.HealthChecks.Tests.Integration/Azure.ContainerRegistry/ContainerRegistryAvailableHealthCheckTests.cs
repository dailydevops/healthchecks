namespace NetEvolve.HealthChecks.Tests.Integration.Azure.ContainerRegistry;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.ContainerRegistry;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

// The tests run against floci-az, which serves the registry on the host name `{registry}.azurecr.io`.
[TestGroup($"{nameof(Azure)}.{nameof(ContainerRegistry)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<ContainerRegistryEmulator>(Shared = SharedType.PerClass)]
public class ContainerRegistryAvailableHealthCheckTests : HealthCheckTestBase
{
    private readonly ContainerRegistryEmulator _server;

    public ContainerRegistryAvailableHealthCheckTests(ContainerRegistryEmulator server) => _server = server;

    [Test]
    public async Task AddAzureContainerRegistry_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureContainerRegistry("ContainerRegistryServiceProviderUnhealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                });
            },
            HealthStatus.Unhealthy, // No ContainerRegistryClient registered
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureContainerRegistry_UseConfiguration_ModeDefaultAzureCredentials_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureContainerRegistry("ContainerRegistryConfigurationUnhealthy"),
            HealthStatus.Unhealthy, // No address configured
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureContainerRegistry:ContainerRegistryConfigurationUnhealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureContainerRegistry_UseOptions_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureContainerRegistry("ContainerRegistryServiceProviderHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 10_000;
                }),
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureContainerRegistry_UseOptions_ModeServiceProvider_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureContainerRegistry("ContainerRegistryKeyedServiceHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.KeyedService = "registry";
                    options.Timeout = 10_000;
                }),
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddKeyedSingleton("registry", (_, _) => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureContainerRegistry_UseOptions_ModeServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
                healthChecks.AddAzureContainerRegistry("ContainerRegistryServiceProviderDegraded", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 0;
                }),
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureContainerRegistry_UseConfiguration_ModeDefaultAzureCredentials_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureContainerRegistry("ContainerRegistryTokenHealthy", options =>
                {
                    options.ConfigureClientOptions = _server.Configure;
                }),
            HealthStatus.Healthy,
            config: config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:AzureContainerRegistry:ContainerRegistryTokenHealthy:Mode",
                            nameof(ClientCreationMode.DefaultAzureCredentials)
                        },
                        { "HealthChecks:AzureContainerRegistry:ContainerRegistryTokenHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:AzureContainerRegistry:ContainerRegistryTokenHealthy:ServiceUri",
                            ContainerRegistryEmulator.ServiceUri
                        },
                    }
                ),
            serviceBuilder: services => services.AddSingleton(ContainerRegistryEmulator.Credential),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureContainerRegistry_UseOptions_ModeDefaultAzureCredentials_WhenUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(healthChecks => healthChecks.AddAzureContainerRegistry("ContainerRegistryUnknown", options =>
                {
                    options.Mode = ClientCreationMode.DefaultAzureCredentials;
                    options.ServiceUri = new Uri(ContainerRegistryEmulator.UnknownServiceUri);
                    options.Timeout = 10_000;
                    options.ConfigureClientOptions = _server.Configure;
                }), HealthStatus.Unhealthy, serviceBuilder: services => services.AddSingleton(ContainerRegistryEmulator.Credential), clearJToken: RemoveMessage, cancellationToken: cancellationToken);

    // The message contains random values, for example the id of the request.
    private static Argon.JToken? RemoveMessage(Argon.JToken? token)
    {
        token?["results"]?[0]?["exception"]?["message"]?.Parent?.Remove();
        return token;
    }
}
