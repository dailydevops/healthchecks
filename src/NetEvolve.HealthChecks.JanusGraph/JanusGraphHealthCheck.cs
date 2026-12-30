namespace NetEvolve.HealthChecks.JanusGraph;

using System.Threading.Tasks;
using Gremlin.Net.Driver;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(JanusGraphOptions), acceptDefaultConfiguration: true)]
internal sealed partial class JanusGraphHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        JanusGraphOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<IGremlinClient>()
            : _serviceProvider.GetRequiredKeyedService<IGremlinClient>(options.KeyedService);

        // The client blocks the calling thread while it reconnects and observes neither the timeout nor the token.
        var commandTask = Task.Run(() => options.CommandAsync.Invoke(client, cancellationToken), cancellationToken)
            .WaitAsync(cancellationToken);

        var (isTimelyResponse, result) = await commandTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The command did not return a successful result.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(IGremlinClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A traversal over vertices needs a graph scan, which servers with `query.force-index=true` reject.
        _ = await client.SubmitAsync<int>("g.inject(1)", cancellationToken: cancellationToken).ConfigureAwait(false);

        return true;
    }
}
