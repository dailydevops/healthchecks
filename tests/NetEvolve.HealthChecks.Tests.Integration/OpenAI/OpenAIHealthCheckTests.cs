namespace NetEvolve.HealthChecks.Tests.Integration.OpenAI;

using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OpenAI;

[TestGroup(nameof(OpenAI))]
[TestGroup("Z03TestGroup")]
[ClassDataSource<Ollama.OllamaContainer>(Shared = SharedType.PerClass)]
public class OpenAIHealthCheckTests : HealthCheckTestBase
{
    // Ollama serves the OpenAI-compatible API below `/v1` and ignores the key.
    private const string ApiKey = "test";

    private readonly Ollama.OllamaContainer _container;

    public OpenAIHealthCheckTests(Ollama.OllamaContainer container) => _container = container;

    private Uri Endpoint => new($"{_container.BaseAddress.TrimEnd('/')}/v1");

    private OpenAIClient CreateClient() =>
        new(new ApiKeyCredential(ApiKey), new OpenAIClientOptions { Endpoint = Endpoint });

    [Test]
    public async Task AddOpenAI_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddOpenAI("TestContainerHealthy", options =>
                {
                    options.Endpoint = Endpoint;
                    options.ApiKey = ApiKey;
                    options.Timeout = 10000; // Set a reasonable timeout
                    options.ClientMode = ClientMode.ApiKey;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddOpenAI("TestContainerDegraded", options =>
                {
                    options.Endpoint = Endpoint;
                    options.ApiKey = ApiKey;
                    options.Timeout = 0;
                    options.ClientMode = ClientMode.ApiKey;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenAI("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenAI:TestContainerHealthy:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:OpenAI:TestContainerHealthy:ApiKey", ApiKey },
                    { "HealthChecks:OpenAI:TestContainerHealthy:Timeout", "10000" },
                    { "HealthChecks:OpenAI:TestContainerHealthy:ClientMode", nameof(ClientMode.ApiKey) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenAI("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenAI:TestContainerDegraded:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:OpenAI:TestContainerDegraded:ApiKey", ApiKey },
                    { "HealthChecks:OpenAI:TestContainerDegraded:Timeout", "0" },
                    { "HealthChecks:OpenAI:TestContainerDegraded:ClientMode", nameof(ClientMode.ApiKey) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseConfiguration_ApiKeyEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenAI("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenAI:TestNoValues:ClientMode", nameof(ClientMode.ApiKey) },
                    { "HealthChecks:OpenAI:TestNoValues:ApiKey", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenAI("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenAI:TestNoValues:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:OpenAI:TestNoValues:ApiKey", ApiKey },
                    { "HealthChecks:OpenAI:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseOptionsWithServiceProvider_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddOpenAI("TestContainerServiceProviderHealthy", options =>
                {
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton<OpenAIClient>(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseOptionsWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string serviceKey = "openai-test-key";

        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddOpenAI("TestContainerKeyedServiceHealthy", options =>
                {
                    options.KeyedService = serviceKey;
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
    public async Task AddOpenAI_UseOptionsWithServiceProvider_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddOpenAI("TestContainerServiceProviderDegraded", options =>
                {
                    options.Timeout = 0;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton<OpenAIClient>(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseConfigurationWithServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenAI("TestContainerServiceProviderHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenAI:TestContainerServiceProviderHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:OpenAI:TestContainerServiceProviderHealthy:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton<OpenAIClient>(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenAI_UseConfigurationWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string serviceKey = "config-openai-test-key";

        await RunAndVerify(
            healthChecks => healthChecks.AddOpenAI("TestContainerKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenAI:TestContainerKeyedServiceHealthy:KeyedService", serviceKey },
                    { "HealthChecks:OpenAI:TestContainerKeyedServiceHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:OpenAI:TestContainerKeyedServiceHealthy:ClientMode",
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
    public async Task AddOpenAI_UseConfigurationWithServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenAI("TestContainerServiceProviderDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenAI:TestContainerServiceProviderDegraded:Timeout", "0" },
                    {
                        "HealthChecks:OpenAI:TestContainerServiceProviderDegraded:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton<OpenAIClient>(_ => CreateClient()),
            cancellationToken: cancellationToken
        );
}
