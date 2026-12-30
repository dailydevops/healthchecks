namespace NetEvolve.HealthChecks.Couchbase;

using System.Threading.Tasks;
using global::Couchbase;
using global::Couchbase.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(CouchbaseOptions), acceptDefaultConfiguration: true)]
internal sealed partial class CouchbaseHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        CouchbaseOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cluster = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ICluster>()
            : _serviceProvider.GetRequiredKeyedService<ICluster>(options.KeyedService);

        var (isTimelyResponse, result) = await options
            .CommandAsync(cluster, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Couchbase health check command returned false.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(ICluster cluster, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = await cluster.PingAsync(_options).ConfigureAwait(false);

        // `All` is true for an empty sequence, but a report without endpoints means that no service was reached.
        var endpoints = result?.Services.Values.SelectMany(service => service).ToArray();

        return endpoints is { Length: > 0 } && endpoints.All(endpoint => endpoint.State == ServiceState.Ok);
    }

    private static readonly PingOptions _options = new PingOptions().ServiceTypes(
        ServiceType.KeyValue,
        ServiceType.Query
    );
}
