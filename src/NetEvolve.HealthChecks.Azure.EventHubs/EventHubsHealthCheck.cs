namespace NetEvolve.HealthChecks.Azure.EventHubs;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(EventHubsOptions), includeWin32Handling: true)]
internal sealed partial class EventHubsHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        EventHubsOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clientFactory = _serviceProvider.GetRequiredService<EventHubsClientFactory>();
        var client = clientFactory.GetClient(name, options, _serviceProvider);

        // A registered client is bound to one event hub, which can differ from the configured one.
        if (!string.Equals(client.EventHubName, options.EventHubName, StringComparison.OrdinalIgnoreCase))
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"The registered client is bound to the event hub '{client.EventHubName}', but '{options.EventHubName}' is configured."
            );
        }

        var (isTimelyResponse, hub) = await client
            .GetEventHubPropertiesAsync(cancellationToken: cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (hub is null)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Event hub not found.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
