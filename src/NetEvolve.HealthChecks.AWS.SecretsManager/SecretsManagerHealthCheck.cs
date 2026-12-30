namespace NetEvolve.HealthChecks.AWS.SecretsManager;

using System;
using System.Collections.Concurrent;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SecretsManagerOptions))]
internal sealed partial class SecretsManagerHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonSecretsManagerClient> _clients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SecretsManagerOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);
        var (isTimelyResponse, response) = await client
            .DescribeSecretAsync(new DescribeSecretRequest { SecretId = options.SecretName }, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (response.DeletedDate is not null)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The secret is scheduled for deletion.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private AmazonSecretsManagerClient GetClient(string name, SecretsManagerOptions options)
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

    private static AmazonSecretsManagerClient CreateClient(SecretsManagerOptions options)
    {
        var config = new AmazonSecretsManagerConfig();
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
            ? new AmazonSecretsManagerClient(config)
            : new AmazonSecretsManagerClient(credentials, config);
    }
}
