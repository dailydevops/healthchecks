namespace NetEvolve.HealthChecks.Milvus;

using System.Threading;
using System.Threading.Tasks;
using global::Milvus.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(MilvusOptions), acceptDefaultConfiguration: true)]
internal sealed partial class MilvusHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        MilvusOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<MilvusClient>()
            : _serviceProvider.GetRequiredKeyedService<MilvusClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .HealthAsync(cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsHealthy)
        {
            // The server can report its reasons in a list that the client does not expose.
            var message = string.IsNullOrWhiteSpace(response.ErrorMsg)
                ? "The Milvus instance reports that it is not healthy."
                : response.ErrorMsg;

            return HealthCheckUnhealthy(failureStatus, name, message);
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
