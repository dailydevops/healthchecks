namespace NetEvolve.HealthChecks.Tests.Integration.Stripe;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Stripe;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Stripe;

[TestGroup(nameof(Stripe))]
[TestGroup("Z03TestGroup")]
[ClassDataSource<StripeMockContainer>(Shared = SharedType.PerClass)]
public class StripeHealthCheckTests : HealthCheckTestBase
{
    private const string ApiKey = StripeMockContainer.ApiKey;

    private readonly StripeMockContainer _container;

    public StripeHealthCheckTests(StripeMockContainer container) => _container = container;

    private Uri Endpoint => _container.Endpoint;

    private StripeClient CreateClient() => new(apiKey: ApiKey, apiBase: Endpoint.ToString().TrimEnd('/'));

    [Test]
    public async Task AddStripe_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddStripe("TestContainerHealthy", options =>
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
    public async Task AddStripe_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddStripe("TestContainerDegraded", options =>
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
    public async Task AddStripe_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddStripe("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Stripe:TestContainerHealthy:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:Stripe:TestContainerHealthy:ApiKey", ApiKey },
                    { "HealthChecks:Stripe:TestContainerHealthy:Timeout", "10000" },
                    { "HealthChecks:Stripe:TestContainerHealthy:ClientMode", nameof(ClientMode.ApiKey) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddStripe_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddStripe("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Stripe:TestContainerDegraded:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:Stripe:TestContainerDegraded:ApiKey", ApiKey },
                    { "HealthChecks:Stripe:TestContainerDegraded:Timeout", "0" },
                    { "HealthChecks:Stripe:TestContainerDegraded:ClientMode", nameof(ClientMode.ApiKey) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddStripe_UseConfiguration_ApiKeyEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddStripe("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Stripe:TestNoValues:ClientMode", nameof(ClientMode.ApiKey) },
                    { "HealthChecks:Stripe:TestNoValues:ApiKey", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddStripe_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddStripe("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Stripe:TestNoValues:Endpoint", Endpoint.ToString() },
                    { "HealthChecks:Stripe:TestNoValues:ApiKey", ApiKey },
                    { "HealthChecks:Stripe:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddStripe_UseOptionsWithServiceProvider_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddStripe("TestContainerServiceProviderHealthy", options =>
                {
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton<IStripeClient>(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddStripe_UseOptionsWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string serviceKey = "stripe-test-key";

        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddStripe("TestContainerKeyedServiceHealthy", options =>
                {
                    options.KeyedService = serviceKey;
                    options.Timeout = 10000;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddKeyedSingleton<IStripeClient>(serviceKey, (_, _) => CreateClient()),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddStripe_UseOptionsWithServiceProvider_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddStripe("TestContainerServiceProviderDegraded", options =>
                {
                    options.Timeout = 0;
                    options.ClientMode = ClientMode.ServiceProvider;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton<IStripeClient>(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddStripe_UseConfigurationWithServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddStripe("TestContainerServiceProviderHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Stripe:TestContainerServiceProviderHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:Stripe:TestContainerServiceProviderHealthy:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton<IStripeClient>(_ => CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddStripe_UseConfigurationWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string serviceKey = "config-stripe-test-key";

        await RunAndVerify(
            healthChecks => healthChecks.AddStripe("TestContainerKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Stripe:TestContainerKeyedServiceHealthy:KeyedService", serviceKey },
                    { "HealthChecks:Stripe:TestContainerKeyedServiceHealthy:Timeout", "10000" },
                    {
                        "HealthChecks:Stripe:TestContainerKeyedServiceHealthy:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddKeyedSingleton<IStripeClient>(serviceKey, (_, _) => CreateClient()),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddStripe_UseConfigurationWithServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddStripe("TestContainerServiceProviderDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Stripe:TestContainerServiceProviderDegraded:Timeout", "0" },
                    {
                        "HealthChecks:Stripe:TestContainerServiceProviderDegraded:ClientMode",
                        nameof(ClientMode.ServiceProvider)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton<IStripeClient>(_ => CreateClient()),
            cancellationToken: cancellationToken
        );
}
