namespace NetEvolve.HealthChecks.OCI.Notifications;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.Common.Retry;
using Oci.OnsService;
using Oci.OnsService.Models;
using Oci.OnsService.Requests;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(NotificationsOptions))]
internal sealed partial class NotificationsHealthCheck
{
    // One request per check. The client forwards the cancellation token only if a retry configuration is set.
    private static readonly RetryConfiguration _noRetry = new RetryConfiguration { MaxAttempts = 0 };

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        NotificationsOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<NotificationControlPlaneClient>()
            : _serviceProvider.GetRequiredKeyedService<NotificationControlPlaneClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .GetTopic(new GetTopicRequest { TopicId = options.TopicId }, _noRetry, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        var state = response.NotificationTopic.LifecycleState;
        if (state is not NotificationTopic.LifecycleStateEnum.Active)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected topic state: {state}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
