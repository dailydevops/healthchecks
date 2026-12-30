namespace NetEvolve.HealthChecks.Azure.Files;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using global::Azure.Core;
using global::Azure.Identity;
using global::Azure.Storage;
using global::Azure.Storage.Files.Shares;
using global::Azure.Storage.Files.Shares.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(FileShareAvailableOptions))]
internal sealed partial class FileShareAvailableHealthCheck
{
    private readonly ConcurrentDictionary<string, ShareServiceClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        FileShareAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        try
        {
            var (isTimelyResponse, _) = await client
                .GetShareClient(options.ShareName)
                .GetPropertiesAsync(cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            return HealthCheckState(isTimelyResponse, name);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"File share `{options.ShareName}` does not exist.");
        }
    }

    private ShareServiceClient GetClient(string name, FileShareAvailableOptions options)
    {
        if (options.Mode == ClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<ShareServiceClient>()
                : _serviceProvider.GetRequiredKeyedService<ShareServiceClient>(options.KeyedService);
        }

        // GetOrAdd alone can run the factory concurrently and would create surplus clients.
        lock (_clients)
        {
            return _clients.GetOrAdd(
                name,
                static (_, state) => CreateClient(state.options, state._serviceProvider),
                (options, _serviceProvider)
            );
        }
    }

    private static ShareServiceClient CreateClient(FileShareAvailableOptions options, IServiceProvider serviceProvider)
    {
        var clientOptions = new ShareClientOptions();
        options.ConfigureClientOptions?.Invoke(clientOptions);

        switch (options.Mode)
        {
            case ClientCreationMode.DefaultAzureCredentials:
                // The service rejects token based requests without an intent.
                clientOptions.ShareTokenIntent ??= ShareTokenIntent.Backup;
                var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();
                return new ShareServiceClient(options.ServiceUri, tokenCredential, clientOptions);
            case ClientCreationMode.ConnectionString:
                return new ShareServiceClient(options.ConnectionString, clientOptions);
            case ClientCreationMode.SharedKey:
                var sharedKeyCredential = new StorageSharedKeyCredential(options.AccountName, options.AccountKey);
                return new ShareServiceClient(options.ServiceUri, sharedKeyCredential, clientOptions);
            case ClientCreationMode.AzureSasCredential:
                var shareUriBuilder = new ShareUriBuilder(options.ServiceUri) { Sas = null };
                var azureSasCredential = new AzureSasCredential(options.ServiceUri!.Query);
                return new ShareServiceClient(shareUriBuilder.ToUri(), azureSasCredential, clientOptions);
            default:
                throw new UnreachableException($"Invalid client creation mode `{options.Mode}`.");
        }
    }
}
