namespace NetEvolve.HealthChecks.AWS.EventBridge;

using System;
using System.Collections.Concurrent;
using Amazon.EventBridge;
using Amazon.EventBridge.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(EventBridgeOptions))]
internal sealed partial class EventBridgeHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonEventBridgeClient> _clients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        EventBridgeOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);
        try
        {
            var (isTimelyResponse, _) = await client
                .DescribeEventBusAsync(new DescribeEventBusRequest { Name = options.EventBusName }, cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            return HealthCheckState(isTimelyResponse, name);
        }
        catch (ResourceNotFoundException)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Event bus `{options.EventBusName}` does not exist.");
        }
    }

    private AmazonEventBridgeClient GetClient(string name, EventBridgeOptions options)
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

    private static AmazonEventBridgeClient CreateClient(EventBridgeOptions options)
    {
        var config = new AmazonEventBridgeConfig();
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

        return credentials is null
            ? new AmazonEventBridgeClient(config)
            : new AmazonEventBridgeClient(credentials, config);
    }
}
