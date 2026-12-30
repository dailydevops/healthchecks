namespace NetEvolve.HealthChecks.AWS.SystemsManager;

using System;
using System.Collections.Concurrent;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SystemsManagerOptions))]
internal sealed partial class SystemsManagerHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonSimpleSystemsManagementClient> _clients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SystemsManagerOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);
        var (isTimelyResponse, response) = await client
            .GetParameterAsync(new GetParameterRequest { Name = options.ParameterName }, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (response.Parameter is null)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The parameter was not returned.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private AmazonSimpleSystemsManagementClient GetClient(string name, SystemsManagerOptions options)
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

    private static AmazonSimpleSystemsManagementClient CreateClient(SystemsManagerOptions options)
    {
        var config = new AmazonSimpleSystemsManagementConfig();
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
            ? new AmazonSimpleSystemsManagementClient(config)
            : new AmazonSimpleSystemsManagementClient(credentials, config);
    }
}
