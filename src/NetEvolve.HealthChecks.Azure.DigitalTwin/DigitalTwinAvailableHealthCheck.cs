namespace NetEvolve.HealthChecks.Azure.DigitalTwin;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.DigitalTwins.Core;
using global::Azure.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(DigitalTwinAvailableOptions))]
internal sealed partial class DigitalTwinAvailableHealthCheck
{
    private readonly ConcurrentDictionary<string, DigitalTwinsClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        DigitalTwinAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        // An instance without any models still returns one empty page.
        var (isTimelyResponse, result) = await HasPageAsync(client, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The Azure Digital Twins instance is not available.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    // Owns the enumerator, which must not be disposed before `MoveNextAsync` has completed.
    private static async Task<bool> HasPageAsync(DigitalTwinsClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

#pragma warning disable CA2007 // Consider calling ConfigureAwait on the awaited task
        await using var enumerator = client
            .GetModelsAsync(cancellationToken: cancellationToken)
            .AsPages(pageSizeHint: 1)
            .GetAsyncEnumerator(cancellationToken);
#pragma warning restore CA2007 // Consider calling ConfigureAwait on the awaited task

        return await enumerator.MoveNextAsync().ConfigureAwait(false);
    }

    private DigitalTwinsClient GetClient(string name, DigitalTwinAvailableOptions options)
    {
        if (options.Mode == ClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<DigitalTwinsClient>()
                : _serviceProvider.GetRequiredKeyedService<DigitalTwinsClient>(options.KeyedService);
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

    private static DigitalTwinsClient CreateClient(
        DigitalTwinAvailableOptions options,
        IServiceProvider serviceProvider
    )
    {
        var clientOptions = new DigitalTwinsClientOptions();
        options.ConfigureClientOptions?.Invoke(clientOptions);

        var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();
        return new DigitalTwinsClient(options.ServiceUri, tokenCredential, clientOptions);
    }
}
