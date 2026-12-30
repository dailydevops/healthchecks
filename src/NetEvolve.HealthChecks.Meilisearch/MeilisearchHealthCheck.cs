namespace NetEvolve.HealthChecks.Meilisearch;

using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using global::Meilisearch;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(MeilisearchOptions), acceptDefaultConfiguration: true)]
internal sealed partial class MeilisearchHealthCheck
{
    private readonly ConcurrentDictionary<string, MeilisearchClient> _meilisearchClients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        MeilisearchOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options, _serviceProvider);

        var commandTask = options.CommandAsync.Invoke(client, cancellationToken);

        var (isTimelyResponse, isResultValid) = await commandTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isResultValid)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Received an invalid response from Meilisearch.");
        }

        return HealthCheckState(isTimelyResponse && isResultValid, name);
    }

    internal static async Task<bool> DefaultCommandAsync(MeilisearchClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // `IsHealthyAsync` hides every exception.
        var health = await client.HealthAsync(cancellationToken).ConfigureAwait(false);

        return string.Equals(health.Status, "available", StringComparison.Ordinal);
    }

    private MeilisearchClient GetClient(string name, MeilisearchOptions options, IServiceProvider serviceProvider)
    {
        if (options.Mode == MeilisearchClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<MeilisearchClient>()
                : serviceProvider.GetRequiredKeyedService<MeilisearchClient>(options.KeyedService);
        }

        lock (_meilisearchClients)
        {
            return _meilisearchClients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    private static MeilisearchClient CreateClient(MeilisearchOptions options) =>
        new MeilisearchClient(options.Host, options.ApiKey);
}
