namespace NetEvolve.HealthChecks.Azure.KeyVault;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Identity;
using global::Azure.Security.KeyVault.Certificates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KeyVaultCertificateAvailableOptions))]
internal sealed partial class KeyVaultCertificateAvailableHealthCheck
{
    private readonly ConcurrentDictionary<string, CertificateClient> _certificateClients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KeyVaultCertificateAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var certificateClient = GetCertificateClient(name, options, _serviceProvider);

        var (isTimelyResponse, result) = await HasPageAsync(certificateClient, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Failed to retrieve certificates from Key Vault.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    // Owns the enumerator, which must not be disposed before `MoveNextAsync` has completed.
    private static async Task<bool> HasPageAsync(CertificateClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

#pragma warning disable CA2007 // Consider calling ConfigureAwait on the awaited task
        await using var enumerator = client
            .GetPropertiesOfCertificatesAsync(cancellationToken: cancellationToken)
            .AsPages(pageSizeHint: 1)
            .GetAsyncEnumerator(cancellationToken);
#pragma warning restore CA2007 // Consider calling ConfigureAwait on the awaited task

        return await enumerator.MoveNextAsync().ConfigureAwait(false);
    }

    private CertificateClient GetCertificateClient(
        string name,
        KeyVaultCertificateAvailableOptions options,
        IServiceProvider serviceProvider
    )
    {
        if (options.Mode == KeyVaultClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<CertificateClient>()
                : serviceProvider.GetRequiredKeyedService<CertificateClient>(options.KeyedService);
        }

        lock (_certificateClients)
        {
            return _certificateClients.GetOrAdd(
                name,
                static (_, state) => CreateCertificateClient(state.options, state.serviceProvider),
                (options, serviceProvider)
            );
        }
    }

    private static CertificateClient CreateCertificateClient(
        KeyVaultCertificateAvailableOptions options,
        IServiceProvider serviceProvider
    )
    {
        CertificateClientOptions? clientOptions = null;
        if (options.ConfigureClientOptions is not null)
        {
            clientOptions = new CertificateClientOptions();
            options.ConfigureClientOptions(clientOptions);
        }

        switch (options.Mode)
        {
            case KeyVaultClientCreationMode.DefaultAzureCredentials:
                var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();
                return new CertificateClient(options.VaultUri, tokenCredential, clientOptions);
            case KeyVaultClientCreationMode.ClientSecretCredential:
                var credential = new global::Azure.Identity.ClientSecretCredential(
                    options.TenantId,
                    options.ClientId,
                    options.ClientSecret
                );
                return new CertificateClient(options.VaultUri, credential, clientOptions);
            default:
                throw new UnreachableException($"Invalid client creation mode `{options.Mode}`.");
        }
    }
}
