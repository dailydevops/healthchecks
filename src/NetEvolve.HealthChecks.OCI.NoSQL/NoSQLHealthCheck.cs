namespace NetEvolve.HealthChecks.OCI.NoSQL;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.Common.Retry;
using Oci.NosqlService;
using Oci.NosqlService.Models;
using Oci.NosqlService.Requests;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(NoSQLOptions))]
internal sealed partial class NoSQLHealthCheck
{
    // One request per check. The client forwards the cancellation token only if a retry configuration is set.
    private static readonly RetryConfiguration _noRetry = new RetryConfiguration { MaxAttempts = 0 };

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        NoSQLOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<NosqlClient>()
            : _serviceProvider.GetRequiredKeyedService<NosqlClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .GetTable(
                new GetTableRequest { TableNameOrId = options.TableNameOrId, CompartmentId = options.CompartmentId },
                _noRetry,
                cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        var state = response.Table.LifecycleState;
        if (state is not (Table.LifecycleStateEnum.Active or Table.LifecycleStateEnum.Updating))
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected table state: {state}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
