namespace NetEvolve.HealthChecks.Weaviate;

using System.Threading;
using System.Threading.Tasks;
using global::Weaviate.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(WeaviateOptions))]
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

        var (isTimelyResponse, isReady) = await client
            .IsReady(cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isReady)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The instance is not reachable or not ready.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
