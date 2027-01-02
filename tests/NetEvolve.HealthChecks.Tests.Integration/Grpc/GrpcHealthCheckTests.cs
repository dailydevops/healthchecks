namespace NetEvolve.HealthChecks.Tests.Integration.Grpc;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Grpc.Health.V1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Grpc;

[TestGroup(nameof(Grpc))]
[TestGroup("Z03TestGroup")]
[ClassDataSource<GrpcServer>(Shared = SharedType.PerClass)]
public class GrpcHealthCheckTests : HealthCheckTestBase
{
    private readonly GrpcServer _server;

    public GrpcHealthCheckTests(GrpcServer server) => _server = server;

    [Test]
    public async Task AddGrpc_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestContainerHealthy", options =>
                {
                    options.Address = _server.Address;
                    options.Timeout = 10000; // Set a reasonable timeout
                    options.ClientMode = ClientMode.Address;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseOptions_WithServiceName_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestServiceNameHealthy", options =>
                {
                    options.Address = _server.Address;
                    options.ServiceName = GrpcServer.ServingService;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.Address;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseOptions_WhenNotServing_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestNotServingUnhealthy", options =>
                {
                    options.Address = _server.Address;
                    options.ServiceName = GrpcServer.NotServingService;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.Address;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseOptions_WhenServiceIsUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestUnknownServiceUnhealthy", options =>
                {
                    options.Address = _server.Address;
                    options.ServiceName = "unknown";
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.Address;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseOptions_WhenProtocolIsNotImplemented_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestNotImplementedUnhealthy", options =>
                {
                    options.Address = _server.AddressWithoutHealthService;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.Address;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestContainerDegraded", options =>
                {
                    options.Address = _server.Address;
                    options.Timeout = 0;
                    options.ClientMode = ClientMode.Address;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddGrpc("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Grpc:TestContainerHealthy:Address", _server.Address.ToString() },
                    { "HealthChecks:Grpc:TestContainerHealthy:Timeout", "10000" },
                    { "HealthChecks:Grpc:TestContainerHealthy:ClientMode", nameof(ClientMode.Address) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddGrpc("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Grpc:TestContainerDegraded:Address", _server.Address.ToString() },
                    { "HealthChecks:Grpc:TestContainerDegraded:Timeout", "0" },
                    { "HealthChecks:Grpc:TestContainerDegraded:ClientMode", nameof(ClientMode.Address) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseConfiguration_AddressEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddGrpc("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Grpc:TestNoValues:ClientMode", nameof(ClientMode.Address) },
                    { "HealthChecks:Grpc:TestNoValues:Address", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddGrpc("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Grpc:TestNoValues:Address", _server.Address.ToString() },
                    { "HealthChecks:Grpc:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseOptionsWithServiceProvider_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestContainerServiceProviderHealthy", options =>
                {
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseOptionsWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string serviceKey = "grpc-test-key";

        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestContainerKeyedServiceHealthy", options =>
                {
                    options.KeyedService = serviceKey;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddKeyedSingleton(serviceKey, (_, _) => _server.CreateClient()),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddGrpc_UseOptionsWithServiceProvider_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddGrpc("TestContainerServiceProviderDegraded", options =>
                {
                    options.Timeout = 0;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseConfigurationWithServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddGrpc("TestContainerServiceProviderHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Grpc:TestContainerServiceProviderHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:Grpc:TestContainerServiceProviderHealthy:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddGrpc_UseConfigurationWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string serviceKey = "config-grpc-test-key";

        await RunAndVerify(
            healthChecks => healthChecks.AddGrpc("TestContainerKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Grpc:TestContainerKeyedServiceHealthy:KeyedService", serviceKey },
                    { "HealthChecks:Grpc:TestContainerKeyedServiceHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:Grpc:TestContainerKeyedServiceHealthy:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddKeyedSingleton(serviceKey, (_, _) => _server.CreateClient()),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddGrpc_UseConfigurationWithServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddGrpc("TestContainerServiceProviderDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Grpc:TestContainerServiceProviderDegraded:Timeout", "0" },
                    {
                        "HealthChecks:Grpc:TestContainerServiceProviderDegraded:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );
}
