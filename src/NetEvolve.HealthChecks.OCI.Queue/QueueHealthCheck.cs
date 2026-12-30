namespace NetEvolve.HealthChecks.OCI.Queue;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.Common.Retry;
using Oci.QueueService;
using Oci.QueueService.Requests;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(QueueOptions))]
internal sealed partial class QueueHealthCheck
{
    // One request per check. The client forwards the cancellation token only if a retry configuration is set.
    private static readonly RetryConfiguration _noRetry = new RetryConfiguration { MaxAttempts = 0 };

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        QueueOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<QueueClient>()
            : _serviceProvider.GetRequiredKeyedService<QueueClient>(options.KeyedService);

        var (isTimelyResponse, _) = await client
            .GetStats(new GetStatsRequest { QueueId = options.QueueId }, _noRetry, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }
}
