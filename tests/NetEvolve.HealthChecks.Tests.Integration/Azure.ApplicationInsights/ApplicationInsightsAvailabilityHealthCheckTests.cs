namespace NetEvolve.HealthChecks.Tests.Integration.Azure.ApplicationInsights;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.ApplicationInsights;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

[TestGroup($"{nameof(Azure)}.{nameof(ApplicationInsights)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<IngestionServer>(Shared = SharedType.PerClass)]
public class ApplicationInsightsAvailabilityHealthCheckTests : HealthCheckTestBase
{
    private readonly IngestionServer _server;

    public ApplicationInsightsAvailabilityHealthCheckTests(IngestionServer server) => _server = server;

    [Test]
    public async Task AddApplicationInsightsAvailability_UseOptions_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddApplicationInsightsAvailability("AppInsightsServiceProviderHealthy", options =>
                {
                    options.Mode = ApplicationInsightsClientCreationMode.ServiceProvider;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services
                    .AddSingleton(_ => new TelemetryConfiguration
                    {
                        ConnectionString = _server.ConnectionString,
                        DisableOfflineStorage = true,
                        EnableLiveMetrics = false,
                    })
                    .AddSingleton<TelemetryClient>(),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddApplicationInsightsAvailability_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddApplicationInsightsAvailability("AppInsightsServiceProviderUnhealthy", options =>
                {
                    options.Mode = ApplicationInsightsClientCreationMode.ServiceProvider;
                    options.Timeout = 1;
                });
            },
            HealthStatus.Unhealthy // No TelemetryClient registered
            ,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddApplicationInsightsAvailability_UseOptions_ModeConnectionString_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddApplicationInsightsAvailability("AppInsightsConnectionStringHealthy", options =>
                {
                    options.Mode = ApplicationInsightsClientCreationMode.ConnectionString;
                    options.ConnectionString = _server.ConnectionString;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddApplicationInsightsAvailability_UseOptions_ModeConnectionString_WithUnknownKey_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddApplicationInsightsAvailability("AppInsightsUnknownKeyUnhealthy", options =>
                {
                    options.Mode = ApplicationInsightsClientCreationMode.ConnectionString;
                    options.ConnectionString =
                        $"InstrumentationKey=00000000-0000-0000-0000-000000000001;IngestionEndpoint={_server.Endpoint}";
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddApplicationInsightsAvailability_UseOptions_ModeInstrumentationKey_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddApplicationInsightsAvailability("AppInsightsInstrumentationKeyHealthy", options =>
                {
                    options.Mode = ApplicationInsightsClientCreationMode.InstrumentationKey;
                    options.InstrumentationKey = IngestionServer.InstrumentationKey;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: _server.Intercept,
            cancellationToken: cancellationToken
        );

    // Configuration-based tests
    [Test]
    public async Task AddApplicationInsightsAvailability_UseConfiguration_ConnectionString_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddApplicationInsightsAvailability("ConfigurationHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:ApplicationInsightsAvailability:ConfigurationHealthy:ConnectionString",
                        _server.ConnectionString
                    },
                    {
                        "HealthChecks:ApplicationInsightsAvailability:ConfigurationHealthy:Mode",
                        nameof(ApplicationInsightsClientCreationMode.ConnectionString)
                    },
                    { "HealthChecks:ApplicationInsightsAvailability:ConfigurationHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddApplicationInsightsAvailability_UseConfiguration_InstrumentationKey_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddApplicationInsightsAvailability("ConfigurationInstrumentationKey"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:ApplicationInsightsAvailability:ConfigurationInstrumentationKey:InstrumentationKey",
                        IngestionServer.InstrumentationKey
                    },
                    {
                        "HealthChecks:ApplicationInsightsAvailability:ConfigurationInstrumentationKey:Mode",
                        nameof(ApplicationInsightsClientCreationMode.InstrumentationKey)
                    },
                    { "HealthChecks:ApplicationInsightsAvailability:ConfigurationInstrumentationKey:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: _server.Intercept,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddApplicationInsightsAvailability_UseConfiguration_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddApplicationInsightsAvailability("ConfigurationUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:ApplicationInsightsAvailability:ConfigurationUnhealthy:ConnectionString",
                        "invalid-connection-string"
                    },
                    {
                        "HealthChecks:ApplicationInsightsAvailability:ConfigurationUnhealthy:Mode",
                        nameof(ApplicationInsightsClientCreationMode.ConnectionString)
                    },
                    { "HealthChecks:ApplicationInsightsAvailability:ConfigurationUnhealthy:Timeout", "1" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
