namespace NetEvolve.HealthChecks.Tests.Integration.Pinecone;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Pinecone;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Pinecone;

[TestGroup(nameof(Pinecone))]
[TestGroup("Z05TestGroup")]
[ClassDataSource<PineconeMock>(Shared = SharedType.PerClass)]
public class PineconeHealthCheckTests : HealthCheckTestBase
{
    private const string ApiKey = PineconeMock.ValidKey;

    private readonly PineconeMock _container;

    public PineconeHealthCheckTests(PineconeMock container) => _container = container;

    private Uri Endpoint => _container.Endpoint;

    private PineconeClient CreateClient() =>
        new(ApiKey, new ClientOptions { BaseUrl = Endpoint.ToString().TrimEnd('/'), MaxRetries = 0 });

    [Test]
    public async Task AddPinecone_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddPinecone("TestContainerHealthy", options =>
                {
                    options.Endpoint = Endpoint;
                    options.ApiKey = ApiKey;
                    options.IndexName = PineconeMock.IndexName;
                    options.Timeout = 10000; // Set a reasonable timeout
                    options.ClientMode = ClientMode.ApiKey;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseOptions_WhenIndexUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddPinecone("TestContainerUnknownUnhealthy", options =>
                {
                    options.Endpoint = Endpoint;
                    options.ApiKey = ApiKey;
                    options.IndexName = "unknown";
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ApiKey;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseOptions_WhenIndexNotReady_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddPinecone("TestContainerNotReadyUnhealthy", options =>
                {
                    options.Endpoint = Endpoint;
                    options.ApiKey = ApiKey;
                    options.IndexName = PineconeMock.InitializingIndexName;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ApiKey;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseOptions_WhenApiKeyInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddPinecone("TestContainerInvalidKeyUnhealthy", options =>
                {
                    options.Endpoint = Endpoint;
                    options.ApiKey = PineconeMock.InvalidKey;
                    options.IndexName = PineconeMock.IndexName;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ApiKey;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseConfiguration_IndexNameEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddPinecone("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Pinecone:TestNoValues:ClientMode", nameof(ClientMode.ApiKey) },
                    { "HealthChecks:Pinecone:TestNoValues:ApiKey", ApiKey },
                    { "HealthChecks:Pinecone:TestNoValues:IndexName", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddPinecone("TestContainerDegraded", options =>
                {
                    options.Endpoint = Endpoint;
                    options.ApiKey = ApiKey;
                    options.IndexName = PineconeMock.IndexName;
                    options.Timeout = 0;
                    options.ClientMode = ClientMode.ApiKey;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddPinecone("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Pinecone:TestContainerHealthy:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:Pinecone:TestContainerHealthy:ApiKey", ApiKey },
                    { "HealthChecks:Pinecone:TestContainerHealthy:IndexName", PineconeMock.IndexName },
                    { "HealthChecks:Pinecone:TestContainerHealthy:Timeout", "10000" },
                    { "HealthChecks:Pinecone:TestContainerHealthy:ClientMode", nameof(ClientMode.ApiKey) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddPinecone("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Pinecone:TestContainerDegraded:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:Pinecone:TestContainerDegraded:ApiKey", ApiKey },
                    { "HealthChecks:Pinecone:TestContainerDegraded:IndexName", PineconeMock.IndexName },
                    { "HealthChecks:Pinecone:TestContainerDegraded:Timeout", "0" },
                    { "HealthChecks:Pinecone:TestContainerDegraded:ClientMode", nameof(ClientMode.ApiKey) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseConfiguration_ApiKeyEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddPinecone("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Pinecone:TestNoValues:ClientMode", nameof(ClientMode.ApiKey) },
                    { "HealthChecks:Pinecone:TestNoValues:ApiKey", "" },
                    { "HealthChecks:Pinecone:TestNoValues:IndexName", PineconeMock.IndexName },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddPinecone("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Pinecone:TestNoValues:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:Pinecone:TestNoValues:ApiKey", ApiKey },
                    { "HealthChecks:Pinecone:TestNoValues:IndexName", PineconeMock.IndexName },
                    { "HealthChecks:Pinecone:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseOptionsWithServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddPinecone("TestContainerServiceProviderHealthy", options =>
                {
                    options.IndexName = PineconeMock.IndexName;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseOptionsWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string serviceKey = "pinecone-test-key";

        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddPinecone("TestContainerKeyedServiceHealthy", options =>
                {
                    options.KeyedService = serviceKey;
                    options.IndexName = PineconeMock.IndexName;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddKeyedSingleton(serviceKey, (_, _) => CreateClient()),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddPinecone_UseOptionsWithServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddPinecone("TestContainerServiceProviderDegraded", options =>
                {
                    options.IndexName = PineconeMock.IndexName;
                    options.Timeout = 0;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseConfigurationWithServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddPinecone("TestContainerServiceProviderHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Pinecone:TestContainerServiceProviderHealthy:IndexName", PineconeMock.IndexName },
                    { "HealthChecks:Pinecone:TestContainerServiceProviderHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:Pinecone:TestContainerServiceProviderHealthy:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddPinecone_UseConfigurationWithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string serviceKey = "config-pinecone-test-key";

        await RunAndVerify(
            healthChecks => healthChecks.AddPinecone("TestContainerKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Pinecone:TestContainerKeyedServiceHealthy:KeyedService", serviceKey },
                    { "HealthChecks:Pinecone:TestContainerKeyedServiceHealthy:IndexName", PineconeMock.IndexName },
                    { "HealthChecks:Pinecone:TestContainerKeyedServiceHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:Pinecone:TestContainerKeyedServiceHealthy:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddKeyedSingleton(serviceKey, (_, _) => CreateClient()),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddPinecone_UseConfigurationWithServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddPinecone("TestContainerServiceProviderDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Pinecone:TestContainerServiceProviderDegraded:IndexName", PineconeMock.IndexName },
                    { "HealthChecks:Pinecone:TestContainerServiceProviderDegraded:Timeout", "0" },
                    {
                        "HealthChecks:Pinecone:TestContainerServiceProviderDegraded:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(_ => CreateClient()),
            cancellationToken: cancellationToken
        );
}
