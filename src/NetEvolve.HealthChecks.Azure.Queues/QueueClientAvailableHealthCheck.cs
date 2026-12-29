namespace NetEvolve.HealthChecks.Azure.Queues;

using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(QueueClientAvailableOptions))]
internal sealed partial class QueueClientAvailableHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        QueueClientAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clientCreation = _serviceProvider.GetRequiredService<ClientCreation>();
        var queueClient = clientCreation.GetQueueServiceClient(name, options, _serviceProvider);
        var queue = queueClient.GetQueueClient(options.QueueName);

        try
        {
            var (isTimelyResponse, _) = await queue
                .GetPropertiesAsync(cancellationToken: cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            return HealthCheckState(isTimelyResponse, name);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Queue `{options.QueueName}` does not exist.");
        }
    }
}
