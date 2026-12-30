namespace NetEvolve.HealthChecks.Weaviate;

using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using global::Weaviate.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(WeaviateOptions), acceptDefaultConfiguration: true)]
internal sealed partial class WeaviateHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        WeaviateOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<WeaviateClient>()
            : _serviceProvider.GetRequiredKeyedService<WeaviateClient>(options.KeyedService);

        var (isTimelyResponse, isReady) = await IsReadyAsync(client, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isReady)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The instance is not reachable or not ready.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<bool> IsReadyAsync(WeaviateClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The first call initializes the client, which keeps a failure forever. Do not trigger it during an outage.
        if (!client.IsInitialized && !await IsServerAvailableAsync(client, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        return await client.IsReady(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<bool> IsServerAvailableAsync(WeaviateClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var httpClient = new HttpClient { Timeout = WeaviateDefaults.DefaultTimeout };
        using var response = await httpClient
            .GetAsync(new Uri(client.Configuration.RestUri, ".well-known/ready"), cancellationToken)
            .ConfigureAwait(false);

        // A gateway can reject this request, because it has no credentials. Only the client can decide then.
        return response.StatusCode < HttpStatusCode.InternalServerError;
    }
}
