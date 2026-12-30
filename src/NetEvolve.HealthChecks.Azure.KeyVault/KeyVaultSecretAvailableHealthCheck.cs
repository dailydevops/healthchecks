namespace NetEvolve.HealthChecks.Azure.KeyVault;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Identity;
using global::Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KeyVaultSecretAvailableOptions))]
internal sealed partial class KeyVaultSecretAvailableHealthCheck
{
    private readonly ConcurrentDictionary<string, SecretClient> _secretClients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KeyVaultSecretAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var secretClient = GetSecretClient(name, options, _serviceProvider);

        var (isTimelyResponse, result) = await HasPageAsync(secretClient, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Failed to retrieve secrets from Key Vault.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    // Owns the enumerator, which must not be disposed before `MoveNextAsync` has completed.
    private static async Task<bool> HasPageAsync(SecretClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

#pragma warning disable CA2007 // Consider calling ConfigureAwait on the awaited task
        await using var enumerator = client
            .GetPropertiesOfSecretsAsync(cancellationToken: cancellationToken)
            .AsPages(pageSizeHint: 1)
            .GetAsyncEnumerator(cancellationToken);
#pragma warning restore CA2007 // Consider calling ConfigureAwait on the awaited task

        return await enumerator.MoveNextAsync().ConfigureAwait(false);
    }

    private SecretClient GetSecretClient(
        string name,
        KeyVaultSecretAvailableOptions options,
        IServiceProvider serviceProvider
    )
    {
        if (options.Mode == KeyVaultClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<SecretClient>()
                : serviceProvider.GetRequiredKeyedService<SecretClient>(options.KeyedService);
        }

        lock (_secretClients)
        {
            return _secretClients.GetOrAdd(
                name,
                static (_, state) => CreateSecretClient(state.options, state.serviceProvider),
                (options, serviceProvider)
            );
        }
    }

    private static SecretClient CreateSecretClient(
        KeyVaultSecretAvailableOptions options,
        IServiceProvider serviceProvider
    )
    {
        SecretClientOptions? clientOptions = null;
        if (options.ConfigureClientOptions is not null)
        {
            clientOptions = new SecretClientOptions();
            options.ConfigureClientOptions(clientOptions);
        }

        switch (options.Mode)
        {
            case KeyVaultClientCreationMode.DefaultAzureCredentials:
                var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();
                return new SecretClient(options.VaultUri, tokenCredential, clientOptions);
            case KeyVaultClientCreationMode.ClientSecretCredential:
                var credential = new global::Azure.Identity.ClientSecretCredential(
                    options.TenantId,
                    options.ClientId,
                    options.ClientSecret
                );
                return new SecretClient(options.VaultUri, credential, clientOptions);
            default:
                throw new UnreachableException($"Invalid client creation mode `{options.Mode}`.");
        }
    }
}
