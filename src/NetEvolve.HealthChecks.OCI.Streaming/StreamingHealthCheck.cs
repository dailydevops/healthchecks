namespace NetEvolve.HealthChecks.OCI.Streaming;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.Common.Retry;
using Oci.StreamingService;
using Oci.StreamingService.Requests;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(StreamingOptions))]
internal sealed partial class StreamingHealthCheck
{
    // One request per check. The client forwards the cancellation token only if a retry configuration is set.
    private static readonly RetryConfiguration _noRetry = new RetryConfiguration { MaxAttempts = 0 };

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        StreamingOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<StreamAdminClient>()
            : _serviceProvider.GetRequiredKeyedService<StreamAdminClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .GetStream(new GetStreamRequest { StreamId = options.StreamId }, _noRetry, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        var state = response.Stream.LifecycleState;
        if (
            state
            is not (
                Oci.StreamingService.Models.Stream.LifecycleStateEnum.Active
                or Oci.StreamingService.Models.Stream.LifecycleStateEnum.Updating
            )
        )
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected stream state: {state}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
