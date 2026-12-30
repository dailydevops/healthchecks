namespace NetEvolve.HealthChecks.Azure.IotHub;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Identity;
using global::Microsoft.Azure.Devices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(IotHubAvailableOptions))]
internal sealed partial class IotHubAvailableHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, ServiceClient> _clients = new(StringComparer.OrdinalIgnoreCase);
    private CachedTokenCredential? _tokenCredential;

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        IotHubAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        var (isTimelyResponse, statistics) = await GetServiceStatisticsAsync(client, options, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (statistics is null)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The Azure IoT Hub returned no service statistics.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private async Task<ServiceStatistics> GetServiceStatisticsAsync(
        ServiceClient client,
        IotHubAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (options.Mode == ClientCreationMode.DefaultAzureCredentials)
        {
            await GetTokenCredential().RefreshAsync(cancellationToken).ConfigureAwait(false);
        }

        return await client.GetServiceStatisticsAsync(cancellationToken).ConfigureAwait(false);
    }

    private ServiceClient GetClient(string name, IotHubAvailableOptions options)
    {
        if (options.Mode == ClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<ServiceClient>()
                : _serviceProvider.GetRequiredKeyedService<ServiceClient>(options.KeyedService);
        }

        // GetOrAdd alone can run the factory concurrently and would create surplus clients.
        lock (_clients)
        {
            return _clients.GetOrAdd(
                name,
                static (_, state) => state.healthCheck.CreateClient(state.options),
                (options, healthCheck: this)
            );
        }
    }

    void IDisposable.Dispose()
    {
        foreach (var client in _clients.Values)
        {
            client.Dispose();
        }

        _clients.Clear();
    }

    private ServiceClient CreateClient(IotHubAvailableOptions options)
    {
        if (options.Mode == ClientCreationMode.ConnectionString)
        {
            return ServiceClient.CreateFromConnectionString(options.ConnectionString);
        }

        return ServiceClient.Create(options.HostName, GetTokenCredential());
    }

    // The token is valid for every hub, so all names share it.
    private CachedTokenCredential GetTokenCredential() =>
        LazyInitializer.EnsureInitialized(ref _tokenCredential, () =>
            new CachedTokenCredential(_serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential())
        );
}
