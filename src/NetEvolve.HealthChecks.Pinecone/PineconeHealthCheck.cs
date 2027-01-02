namespace NetEvolve.HealthChecks.Pinecone;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::Pinecone;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(PineconeOptions), acceptDefaultConfiguration: true)]
internal sealed partial class PineconeHealthCheck
{
    private readonly ConcurrentDictionary<string, PineconeClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        PineconeOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        try
        {
            // The description is read from the control plane. The check never reads or writes a vector.
            var (isTimelyResponse, index) = await client
                .DescribeIndexAsync(options.IndexName!, cancellationToken: cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            if (!index.Status.Ready)
            {
                return HealthCheckUnhealthy(
                    failureStatus,
                    name,
                    $"The index `{options.IndexName}` is not ready. State: {index.Status.State}."
                );
            }

            return HealthCheckState(isTimelyResponse, name);
        }
        catch (NotFoundError)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"The index `{options.IndexName}` does not exist.");
        }
    }

    private PineconeClient GetClient(string name, PineconeOptions options)
    {
        if (options.ClientMode == ClientMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<PineconeClient>()
                : _serviceProvider.GetRequiredKeyedService<PineconeClient>(options.KeyedService);
        }

        // GetOrAdd alone can run the factory concurrently and would create surplus clients.
        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    private static PineconeClient CreateClient(PineconeOptions options)
    {
        // One request per check. The default of the client library repeats a failed request.
        // The client appends the path to the base URL, so it must not end with a slash.
        var clientOptions = options.Endpoint is null
            ? new ClientOptions { MaxRetries = 0 }
            : new ClientOptions { MaxRetries = 0, BaseUrl = options.Endpoint.ToString().TrimEnd('/') };

        return new PineconeClient(options.ApiKey, clientOptions);
    }
}
