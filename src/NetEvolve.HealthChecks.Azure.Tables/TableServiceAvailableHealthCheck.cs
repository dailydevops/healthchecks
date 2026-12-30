namespace NetEvolve.HealthChecks.Azure.Tables;

using System.Threading;
using System.Threading.Tasks;
using global::Azure.Data.Tables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(TableServiceAvailableOptions))]
internal sealed partial class TableServiceAvailableHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        TableServiceAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clientCreation = _serviceProvider.GetRequiredService<ClientCreation>();
        var tableClient = clientCreation.GetTableServiceClient(name, options, _serviceProvider);

        var (isTimelyResponse, result) = await HasPageAsync(tableClient, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"The Table Service '{name}' is not available.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    // Owns the enumerator, which must not be disposed before `MoveNextAsync` has completed.
    private static async Task<bool> HasPageAsync(TableServiceClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

#pragma warning disable CA2007 // Consider calling ConfigureAwait on the awaited task
        await using var enumerator = client
            .QueryAsync(maxPerPage: 1, cancellationToken: cancellationToken)
            .AsPages()
            .GetAsyncEnumerator(cancellationToken);
#pragma warning restore CA2007 // Consider calling ConfigureAwait on the awaited task

        return await enumerator.MoveNextAsync().ConfigureAwait(false);
    }
}
