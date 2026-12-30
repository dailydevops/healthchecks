namespace NetEvolve.HealthChecks.Temporal;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;
using Temporalio.Client;

[ConfigurableHealthCheck(typeof(TemporalOptions), acceptDefaultConfiguration: true)]
internal sealed partial class TemporalHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        TemporalOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ITemporalClient>()
            : _serviceProvider.GetRequiredKeyedService<ITemporalClient>(options.KeyedService);

        var (isTimelyResponse, isServing) = await client
            .Connection.CheckHealthAsync(options: new RpcOptions { CancellationToken = cancellationToken })
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isServing)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The service is not serving.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
