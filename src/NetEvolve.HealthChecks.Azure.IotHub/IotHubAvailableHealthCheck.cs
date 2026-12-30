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

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        IotHubAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        var (isTimelyResponse, statistics) = await client
            .GetServiceStatisticsAsync(cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (statistics is null)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The Azure IoT Hub returned no service statistics.");
        }

        return HealthCheckState(isTimelyResponse, name);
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
                static (_, state) => CreateClient(state.options, state._serviceProvider),
                (options, _serviceProvider)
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

    private static ServiceClient CreateClient(IotHubAvailableOptions options, IServiceProvider serviceProvider)
    {
        if (options.Mode == ClientCreationMode.ConnectionString)
        {
            return ServiceClient.CreateFromConnectionString(options.ConnectionString);
        }

        var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();
        return ServiceClient.Create(options.HostName, tokenCredential);
    }
}
