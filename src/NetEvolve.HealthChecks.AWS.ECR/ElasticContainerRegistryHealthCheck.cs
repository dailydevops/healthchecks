namespace NetEvolve.HealthChecks.AWS.ECR;

using System;
using System.Collections.Concurrent;
using Amazon.ECR;
using Amazon.ECR.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ElasticContainerRegistryOptions))]
internal sealed partial class ElasticContainerRegistryHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonECRClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        ElasticContainerRegistryOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);
        try
        {
            var (isTimelyResponse, _) = await client
                .DescribeRepositoriesAsync(
                    new DescribeRepositoriesRequest { RepositoryNames = [options.RepositoryName] },
                    cancellationToken
                )
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            return HealthCheckState(isTimelyResponse, name);
        }
        catch (RepositoryNotFoundException)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Repository `{options.RepositoryName}` does not exist.");
        }
    }

    private AmazonECRClient GetClient(string name, ElasticContainerRegistryOptions options)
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

    private static AmazonECRClient CreateClient(ElasticContainerRegistryOptions options)
    {
        var config = new AmazonECRConfig();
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

        return credentials is null ? new AmazonECRClient(config) : new AmazonECRClient(credentials, config);
    }
}
