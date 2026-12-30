namespace NetEvolve.HealthChecks.AWS.KMS;

using System;
using System.Collections.Concurrent;
using Amazon.KeyManagementService;
using Amazon.KeyManagementService.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KeyManagementServiceOptions))]
internal sealed partial class KeyManagementServiceHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonKeyManagementServiceClient> _clients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KeyManagementServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);
        var (isTimelyResponse, response) = await client
            .DescribeKeyAsync(new DescribeKeyRequest { KeyId = options.KeyId }, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (response.KeyMetadata.KeyState != KeyState.Enabled)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected key state: {response.KeyMetadata.KeyState}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private AmazonKeyManagementServiceClient GetClient(string name, KeyManagementServiceOptions options)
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

    private static AmazonKeyManagementServiceClient CreateClient(KeyManagementServiceOptions options)
    {
        var config = new AmazonKeyManagementServiceConfig();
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
            ? new AmazonKeyManagementServiceClient(config)
            : new AmazonKeyManagementServiceClient(credentials, config);
    }
}
