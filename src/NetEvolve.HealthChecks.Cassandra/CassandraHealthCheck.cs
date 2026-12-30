namespace NetEvolve.HealthChecks.Cassandra;

using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using global::Cassandra;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(CassandraOptions), acceptDefaultConfiguration: true)]
internal sealed partial class CassandraHealthCheck
{
    // One session per cluster, as recommended by the driver. The cluster owns its sessions and disposes them.
    private static readonly ConditionalWeakTable<ICluster, Task<ISession>> _sessions = [];

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        CassandraOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cluster = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ICluster>()
            : _serviceProvider.GetRequiredKeyedService<ICluster>(options.KeyedService);

        var commandTask = options.CommandAsync.Invoke(cluster, cancellationToken);

        var (isTimelyResponse, result) = await commandTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The Cassandra command did not return a valid result.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(ICluster cluster, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var session = await GetSessionAsync(cluster).ConfigureAwait(false);

        var result = await session
            .ExecuteAsync(new SimpleStatement("SELECT release_version FROM system.local"))
            .ConfigureAwait(false);

        return result?.Any() == true;
    }

    private static Task<ISession> GetSessionAsync(ICluster cluster)
    {
        lock (_sessions)
        {
            // A failed connection attempt must not be reused, the next probe has to retry.
            if (!_sessions.TryGetValue(cluster, out var session) || session.IsFaulted || session.IsCanceled)
            {
                session = cluster.ConnectAsync();
                _sessions.AddOrUpdate(cluster, session);
            }

            return session;
        }
    }
}
