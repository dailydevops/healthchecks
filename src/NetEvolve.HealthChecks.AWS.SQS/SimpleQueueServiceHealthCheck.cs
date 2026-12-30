namespace NetEvolve.HealthChecks.AWS.SQS;

using System;
using System.Collections.Concurrent;
using System.Net;
using Amazon.SQS;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SimpleQueueServiceOptions))]
internal sealed partial class SimpleQueueServiceHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonSQSClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SimpleQueueServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);
        var (isTimelyResponse, response) = await client
            .GetQueueUrlAsync(options.QueueName, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (response.HttpStatusCode != HttpStatusCode.OK)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"Unexpected HTTP status code: {response.HttpStatusCode}."
            );
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private AmazonSQSClient GetClient(string name, SimpleQueueServiceOptions options)
    {
        // GetOrAdd alone can run the factory concurrently and would leak the surplus client.
        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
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

    private static AmazonSQSClient CreateClient(SimpleQueueServiceOptions options)
    {
        var config = new AmazonSQSConfig();
        // Both properties reset each other, even if the assigned value is null.
        if (!string.IsNullOrWhiteSpace(options.ServiceUrl))
        {
            config.ServiceURL = options.ServiceUrl;
            config.AuthenticationRegion = options.RegionEndpoint?.SystemName;
        }
        else
        {
            config.RegionEndpoint = options.RegionEndpoint;
        }

        var credentials = options.GetCredentials();

        return credentials is null ? new AmazonSQSClient(config) : new AmazonSQSClient(credentials, config);
    }
}
