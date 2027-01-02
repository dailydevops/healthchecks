namespace NetEvolve.HealthChecks.Tests.Integration.Azure.MonitorLogs;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.MonitorLogs;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

// The tests run against floci-az, which answers the query API of Log Analytics.
[TestGroup($"{nameof(Azure)}.{nameof(MonitorLogs)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<MonitorLogsEmulator>(Shared = SharedType.PerClass)]
public class MonitorLogsAvailableHealthCheckTests : HealthCheckTestBase
{
    private readonly MonitorLogsEmulator _server;

    public MonitorLogsAvailableHealthCheckTests(MonitorLogsEmulator server) => _server = server;

    [Test]
    public async Task AddAzureMonitorLogs_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureMonitorLogs("MonitorLogsServiceProviderUnhealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.WorkspaceId = _server.WorkspaceId;
                });
            },
            HealthStatus.Unhealthy, // No LogsQueryClient registered
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureMonitorLogs_UseConfiguration_ModeDefaultAzureCredentials_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureMonitorLogs("MonitorLogsConfigurationUnhealthy"),
            HealthStatus.Unhealthy, // No workspace configured
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureMonitorLogs:MonitorLogsConfigurationUnhealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureMonitorLogs_UseOptions_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureMonitorLogs("MonitorLogsServiceProviderHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 10_000;
                    options.WorkspaceId = _server.WorkspaceId;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureMonitorLogs_UseOptions_ModeServiceProvider_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureMonitorLogs("MonitorLogsKeyedServiceHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.KeyedService = "logs";
                    options.Timeout = 10_000;
                    options.WorkspaceId = _server.WorkspaceId;
                });
            },
            HealthStatus.Healthy,
            // Only the keyed client is registered, so that a fallback to the client without a key fails.
            serviceBuilder: services => services.AddKeyedSingleton("logs", (_, _) => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureMonitorLogs_UseOptions_ModeServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureMonitorLogs("MonitorLogsServiceProviderDegraded", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.Timeout = 0;
                    options.WorkspaceId = _server.WorkspaceId;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureMonitorLogs_UseConfiguration_ModeDefaultAzureCredentials_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureMonitorLogs("MonitorLogsTokenHealthy", options =>
                {
                    options.ConfigureClientOptions = _server.Configure;
                });
            },
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureMonitorLogs:MonitorLogsTokenHealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                    { "HealthChecks:AzureMonitorLogs:MonitorLogsTokenHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:AzureMonitorLogs:MonitorLogsTokenHealthy:ServiceUri",
                        _server.ServiceUri.ToString()
                    },
                    { "HealthChecks:AzureMonitorLogs:MonitorLogsTokenHealthy:WorkspaceId", _server.WorkspaceId },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(MonitorLogsEmulator.Credential),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureMonitorLogs_UseOptions_ModeDefaultAzureCredentials_WhenUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureMonitorLogs("MonitorLogsUnknown", options =>
                {
                    options.Mode = ClientCreationMode.DefaultAzureCredentials;
                    options.ServiceUri = _server.ServiceUri;
                    options.Timeout = 10_000;
                    options.WorkspaceId = MonitorLogsEmulator.UnknownWorkspaceId;
                    options.ConfigureClientOptions = _server.Configure;
                });
            },
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton(MonitorLogsEmulator.Credential),
            clearJToken: RemoveMessage,
            cancellationToken: cancellationToken
        );

    // The message contains random values, for example the id of the request.
    private static Argon.JToken? RemoveMessage(Argon.JToken? token)
    {
        token?["results"]?[0]?["exception"]?["message"]?.Parent?.Remove();
        return token;
    }
}
