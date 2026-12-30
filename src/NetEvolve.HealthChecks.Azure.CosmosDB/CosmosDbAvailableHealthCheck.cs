namespace NetEvolve.HealthChecks.Azure.CosmosDB;

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Identity;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(CosmosDbAvailableOptions))]
internal sealed partial class CosmosDbAvailableHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, CosmosClient> _cosmosClients = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposedValue;

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        CosmosDbAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cosmosClient = GetCosmosClient(name, options, _serviceProvider);

        var readTask = ReadAccountPropertiesAsync(cosmosClient, options, cancellationToken);

        var (isValid, result) = await readTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Database `{options.DatabaseId}` does not exist.");
        }

        return HealthCheckState(isValid, name);
    }

    private static async Task<bool> ReadAccountPropertiesAsync(
        Microsoft.Azure.Cosmos.CosmosClient client,
        CosmosDbAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Also required if a database is configured: the client retries a database read for minutes when the gateway is
        // unreachable, and in direct mode the read bypasses the gateway. The account read reports this quickly.
        _ = await client.ReadAccountAsync().ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(options.DatabaseId))
        {
            try
            {
                _ = await client
                    .GetDatabase(options.DatabaseId)
                    .ReadAsync(cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }
        }

        return true;
    }

    private CosmosClient GetCosmosClient(
        string name,
        CosmosDbAvailableOptions options,
        IServiceProvider serviceProvider
    )
    {
        if (options.Mode == CosmosDbClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<CosmosClient>()
                : serviceProvider.GetRequiredKeyedService<CosmosClient>(options.KeyedService);
        }

        lock (_cosmosClients)
        {
            return _cosmosClients.GetOrAdd(
                name,
                static (_, state) => CreateCosmosClient(state.options, state.serviceProvider),
                (options, serviceProvider)
            );
        }
    }

    internal static CosmosClient CreateCosmosClient(CosmosDbAvailableOptions options, IServiceProvider serviceProvider)
    {
        var clientOptions = new CosmosClientOptions();
        options.ClientConfiguration?.Invoke(clientOptions);

#pragma warning disable IDE0010 // Add missing cases
        switch (options.Mode)
        {
            case CosmosDbClientCreationMode.DefaultAzureCredentials:
                var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();
                return new CosmosClient(options.AccountEndpoint!.ToString(), tokenCredential, clientOptions);
            case CosmosDbClientCreationMode.ConnectionString:
                return new CosmosClient(options.ConnectionString, clientOptions);
            case CosmosDbClientCreationMode.AccountKey:
                return new CosmosClient(options.AccountEndpoint!.ToString(), options.AccountKey, clientOptions);
            default:
                throw new UnreachableException($"Invalid client creation mode `{options.Mode}`.");
        }
#pragma warning restore IDE0010 // Add missing cases
    }

    private void DisposeInternal(bool disposing)
    {
        if (!_disposedValue)
        {
            if (disposing)
            {
                _ = Parallel.ForEach(_cosmosClients.Values, client => client.Dispose());
                _cosmosClients.Clear();
            }

            _disposedValue = true;
        }
    }

    void IDisposable.Dispose()
    {
        DisposeInternal(disposing: true);
        GC.SuppressFinalize(this);
    }
}
