namespace NetEvolve.HealthChecks.Azure.KeyVault;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Identity;
using global::Azure.Security.KeyVault.Keys;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KeyVaultKeyAvailableOptions))]
internal sealed partial class KeyVaultKeyAvailableHealthCheck
{
    private readonly ConcurrentDictionary<string, KeyClient> _keyClients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KeyVaultKeyAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var keyClient = GetKeyClient(name, options, _serviceProvider);

        var (isTimelyResponse, result) = await HasPageAsync(keyClient, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Failed to retrieve keys from Key Vault.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    // Owns the enumerator, which must not be disposed before `MoveNextAsync` has completed.
    private static async Task<bool> HasPageAsync(KeyClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

#pragma warning disable CA2007 // Consider calling ConfigureAwait on the awaited task
        await using var enumerator = client
            .GetPropertiesOfKeysAsync(cancellationToken: cancellationToken)
            .AsPages(pageSizeHint: 1)
            .GetAsyncEnumerator(cancellationToken);
#pragma warning restore CA2007 // Consider calling ConfigureAwait on the awaited task

        return await enumerator.MoveNextAsync().ConfigureAwait(false);
    }

    private KeyClient GetKeyClient(string name, KeyVaultKeyAvailableOptions options, IServiceProvider serviceProvider)
    {
        if (options.Mode == KeyVaultClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<KeyClient>()
                : serviceProvider.GetRequiredKeyedService<KeyClient>(options.KeyedService);
        }

        lock (_keyClients)
        {
            return _keyClients.GetOrAdd(
                name,
                static (_, state) => CreateKeyClient(state.options, state.serviceProvider),
                (options, serviceProvider)
            );
        }
    }

    private static KeyClient CreateKeyClient(KeyVaultKeyAvailableOptions options, IServiceProvider serviceProvider)
    {
        KeyClientOptions? clientOptions = null;
        if (options.ConfigureClientOptions is not null)
        {
            clientOptions = new KeyClientOptions();
            options.ConfigureClientOptions(clientOptions);
        }

        switch (options.Mode)
        {
            case KeyVaultClientCreationMode.DefaultAzureCredentials:
                var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();
                return new KeyClient(options.VaultUri, tokenCredential, clientOptions);
            case KeyVaultClientCreationMode.ClientSecretCredential:
                var credential = new global::Azure.Identity.ClientSecretCredential(
                    options.TenantId,
                    options.ClientId,
                    options.ClientSecret
                );
                return new KeyClient(options.VaultUri, credential, clientOptions);
            default:
                throw new UnreachableException($"Invalid client creation mode `{options.Mode}`.");
        }
    }
}
