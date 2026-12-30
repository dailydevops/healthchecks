namespace NetEvolve.HealthChecks.Tests.Integration.Azure.IotHub;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.IotHub;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

// There is no emulator for Azure IoT Hub, a mock server simulates the responses.
[TestGroup($"{nameof(Azure)}.{nameof(IotHub)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<IotHubMock>(Shared = SharedType.PerClass)]
public class IotHubAvailableHealthCheckTests : HealthCheckTestBase
{
    private readonly IotHubMock _server;

    public IotHubAvailableHealthCheckTests(IotHubMock server) => _server = server;

    [Test]
    public async Task AddAzureIotHub_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureIotHub("IotHubServiceProviderUnhealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                });
            },
            HealthStatus.Unhealthy, // No ServiceClient registered
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureIotHub_UseConfiguration_ModeDefaultAzureCredentials_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureIotHub("IotHubConfigurationUnhealthy"),
            HealthStatus.Unhealthy, // No address configured
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureIotHub:IotHubConfigurationUnhealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureIotHub_UseOptions_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddAzureIotHub("IotHubServiceProviderHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 10_000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddAzureIotHub_UseOptions_ModeServiceProvider_WithToken_Healthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddAzureIotHub("IotHubTokenHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 10_000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton(_ => _server.CreateClientWithToken()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddAzureIotHub_UseConfiguration_ModeServiceProvider_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureIotHub("IotHubKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config: config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:AzureIotHub:IotHubKeyedServiceHealthy:Mode",
                            nameof(ClientCreationMode.ServiceProvider)
                        },
                        { "HealthChecks:AzureIotHub:IotHubKeyedServiceHealthy:KeyedService", "iothub" },
                        { "HealthChecks:AzureIotHub:IotHubKeyedServiceHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services => services.AddKeyedSingleton("iothub", (_, _) => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureIotHub_UseOptions_ModeServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddAzureIotHub("IotHubServiceProviderDegraded", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddAzureIotHub_UseOptions_ModeServiceProvider_WhenRejected_Unhealthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddAzureIotHub("IotHubRejected", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 10_000;
                }), HealthStatus.Unhealthy, serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient("unknown")), clearJToken: RemoveMessage, cancellationToken: cancellationToken);

    // The message contains random values, for example the id of the request.
    private static Argon.JToken? RemoveMessage(Argon.JToken? token)
    {
        token?["results"]?[0]?["exception"]?["message"]?.Parent?.Remove();
        return token;
    }
}
