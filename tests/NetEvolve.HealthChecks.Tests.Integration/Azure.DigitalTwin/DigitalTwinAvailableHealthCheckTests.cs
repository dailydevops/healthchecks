namespace NetEvolve.HealthChecks.Tests.Integration.Azure.DigitalTwin;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.DigitalTwin;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

// There is no emulator for Azure Digital Twins, a mock server simulates the responses.
[TestGroup($"{nameof(Azure)}.{nameof(DigitalTwin)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<DigitalTwinMock>(Shared = SharedType.PerClass)]
public class DigitalTwinAvailableHealthCheckTests : HealthCheckTestBase
{
    private readonly DigitalTwinMock _server;

    public DigitalTwinAvailableHealthCheckTests(DigitalTwinMock server) => _server = server;

    [Test]
    public async Task AddAzureDigitalTwin_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureDigitalTwin("DigitalTwinServiceProviderUnhealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                });
            },
            HealthStatus.Unhealthy, // No DigitalTwinsClient registered
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureDigitalTwin_UseConfiguration_ModeDefaultAzureCredentials_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureDigitalTwin("DigitalTwinConfigurationUnhealthy"),
            HealthStatus.Unhealthy, // No address configured
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureDigitalTwin:DigitalTwinConfigurationUnhealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureDigitalTwin_UseOptions_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureDigitalTwin("DigitalTwinServiceProviderHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 10_000;
                }),
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureDigitalTwin_UseOptions_ModeServiceProvider_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(healthChecks => healthChecks.AddAzureDigitalTwin("DigitalTwinKeyedServiceHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.KeyedService = "twins";
                    options.Timeout = 10_000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton("twins", (_, _) => _server.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddAzureDigitalTwin_UseOptions_ModeServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureDigitalTwin("DigitalTwinServiceProviderDegraded", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 0;
                }),
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureDigitalTwin_UseConfiguration_ModeDefaultAzureCredentials_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureDigitalTwin("DigitalTwinTokenHealthy", options =>
                {
                    options.ConfigureClientOptions = _server.Configure;
                }),
            HealthStatus.Healthy,
            config: config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:AzureDigitalTwin:DigitalTwinTokenHealthy:Mode",
                            nameof(ClientCreationMode.DefaultAzureCredentials)
                        },
                        { "HealthChecks:AzureDigitalTwin:DigitalTwinTokenHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:AzureDigitalTwin:DigitalTwinTokenHealthy:ServiceUri",
                            DigitalTwinMock.ServiceUri
                        },
                    }
                ),
            serviceBuilder: services => services.AddSingleton(DigitalTwinMock.Credential),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureDigitalTwin_UseOptions_ModeDefaultAzureCredentials_WhenRejected_Unhealthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddAzureDigitalTwin("DigitalTwinTokenRejected", options =>
                {
                    options.Mode = ClientCreationMode.DefaultAzureCredentials;
                    options.ServiceUri = new Uri(DigitalTwinMock.ServiceUri);
                    options.Timeout = 10_000;
                    options.ConfigureClientOptions = _server.Configure;
                }), HealthStatus.Unhealthy, serviceBuilder: services => services.AddSingleton(DigitalTwinMock.RejectedCredential), clearJToken: RemoveMessage, cancellationToken: cancellationToken);

    // The message contains random values, for example the id of the request.
    private static Argon.JToken? RemoveMessage(Argon.JToken? token)
    {
        token?["results"]?[0]?["exception"]?["message"]?.Parent?.Remove();
        return token;
    }
}
