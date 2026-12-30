namespace NetEvolve.HealthChecks.AWS.Kinesis;

using System;
using System.Collections.Concurrent;
using Amazon.Kinesis;
using Amazon.Kinesis.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KinesisOptions))]
internal sealed partial class KinesisHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonKinesisClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KinesisOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);
        var (isTimelyResponse, response) = await client
            .DescribeStreamSummaryAsync(
                new DescribeStreamSummaryRequest { StreamName = options.StreamName },
                cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        // A stream stays readable and writable while it is updated.
        var status = response.StreamDescriptionSummary.StreamStatus;
        if (status != StreamStatus.ACTIVE && status != StreamStatus.UPDATING)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected stream status: {status}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private AmazonKinesisClient GetClient(string name, KinesisOptions options)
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

    private static AmazonKinesisClient CreateClient(KinesisOptions options)
    {
        var config = new AmazonKinesisConfig();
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

        return credentials is null ? new AmazonKinesisClient(config) : new AmazonKinesisClient(credentials, config);
    }
}
