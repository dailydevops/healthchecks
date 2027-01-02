namespace NetEvolve.HealthChecks.Tests.Integration.Azure.KeyVault;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.KeyVault;

[TestGroup("Azure.KeyVault")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<LowkeyVaultAccess>(Shared = SharedType.PerClass)]
public class KeyVaultKeyAvailableHealthCheckTests : HealthCheckTestBase
{
    private readonly LowkeyVaultAccess _container;

    public KeyVaultKeyAvailableHealthCheckTests(LowkeyVaultAccess container) => _container = container;

    [Test]
    public async Task AddKeyVaultKeyAvailability_UseOptions_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddKeyVaultKeyAvailability("KeyVaultServiceProviderHealthy", options =>
                {
                    options.Mode = KeyVaultClientCreationMode.ServiceProvider;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_container.GetKeyClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddKeyVaultKeyAvailability_UseOptions_ModeServiceProviderKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddKeyVaultKeyAvailability("KeyVaultKeyedServiceHealthy", options =>
                {
                    options.KeyedService = "keyvault-test";
                    options.Mode = KeyVaultClientCreationMode.ServiceProvider;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            // Only the keyed client is registered, so that a fallback to the client without a key fails.
            serviceBuilder: services =>
                services.AddKeyedSingleton("keyvault-test", (_, _) => _container.GetKeyClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddKeyVaultKeyAvailability_UseOptions_ModeServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddKeyVaultKeyAvailability("KeyVaultServiceProviderDegraded", options =>
                {
                    options.Mode = KeyVaultClientCreationMode.ServiceProvider;
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(_container.GetKeyClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddKeyVaultKeyAvailability_UseOptions_ModeDefaultAzureCredentials_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddKeyVaultKeyAvailability("KeyVaultDefaultAzureCredentialsHealthy", options =>
                {
                    options.VaultUri = _container.VaultUri;
                    options.Mode = KeyVaultClientCreationMode.DefaultAzureCredentials;
                    options.Timeout = 10000;
                    options.ConfigureClientOptions = _container.ConfigureKeyClientOptions;
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton<TokenCredential>(_container.Credential),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddKeyVaultKeyAvailability_UseOptions_ModeDefaultAzureCredentials_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddKeyVaultKeyAvailability("KeyVaultDefaultAzureCredentialsDegraded", options =>
                {
                    options.VaultUri = _container.VaultUri;
                    options.Mode = KeyVaultClientCreationMode.DefaultAzureCredentials;
                    options.Timeout = 0;
                    options.ConfigureClientOptions = _container.ConfigureKeyClientOptions;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton<TokenCredential>(_container.Credential),
            cancellationToken: cancellationToken
        );

    [Test]
    [Skip(
        "ClientSecretCredential mode requires Azure AD authentication, which is not supported in the LowkeyVault test setup."
    )]
    public async Task AddKeyVaultKeyAvailability_UseOptions_ModeClientSecretCredential_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddKeyVaultKeyAvailability("KeyVaultClientSecretCredentialHealthy", options =>
                {
                    options.VaultUri = _container.VaultUri;
                    options.Mode = KeyVaultClientCreationMode.ClientSecretCredential;
                    options.TenantId = "test-tenant";
                    options.ClientId = "test-client";
                    options.ClientSecret = "test-secret";
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    // Configuration-based tests

    [Test]
    public async Task AddKeyVaultKeyAvailability_UseConfiguration_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddKeyVaultKeyAvailability("KeyVaultConfigurationHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(System.StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureKeyVaultKey:KeyVaultConfigurationHealthy:Mode",
                        nameof(KeyVaultClientCreationMode.ServiceProvider)
                    },
                    { "HealthChecks:AzureKeyVaultKey:KeyVaultConfigurationHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(_container.GetKeyClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddKeyVaultKeyAvailability_UseConfiguration_ModeServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddKeyVaultKeyAvailability("KeyVaultConfigurationDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(System.StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureKeyVaultKey:KeyVaultConfigurationDegraded:Mode",
                        nameof(KeyVaultClientCreationMode.ServiceProvider)
                    },
                    { "HealthChecks:AzureKeyVaultKey:KeyVaultConfigurationDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(_container.GetKeyClient()),
            cancellationToken: cancellationToken
        );
}
