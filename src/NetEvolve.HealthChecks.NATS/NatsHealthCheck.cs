namespace NetEvolve.HealthChecks.NATS;

using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using global::NATS.Client.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

/// <summary>
/// Health check implementation for NATS, using the <c>NATS.Net</c> package.
/// </summary>
[ConfigurableHealthCheck(typeof(NatsOptions), acceptDefaultConfiguration: true)]
internal sealed partial class NatsHealthCheck
{
    // With `RetryOnInitialConnect` a connect call only ends with a connection. So probes share the pending one.
    private static readonly ConditionalWeakTable<INatsConnection, Task> _connects = [];

    /// <inheritdoc />
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        NatsOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var connection = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<INatsConnection>()
            : _serviceProvider.GetRequiredKeyedService<INatsConnection>(options.KeyedService);

        var (isTimelyResponse, isConnected) = await IsConnectedAsync(connection, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isConnected)
        {
            return HealthCheckUnhealthy(failureStatus, name, "NATS connection is not connected.");
        }

        return HealthCheckState(isTimelyResponse && isConnected, name);
    }

    private static async Task<bool> IsConnectedAsync(INatsConnection connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (connection.ConnectionState is NatsConnectionState.Closed or NatsConnectionState.Connecting)
        {
            // The client connects on first use. While it is connecting, the call waits for the running attempt.
            await ConnectAsync(connection, cancellationToken).ConfigureAwait(false);
        }

        if (connection.ConnectionState != NatsConnectionState.Open)
        {
            return false;
        }

        // The state is only known locally. The client itself does not limit the wait for the response to a ping.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(connection.Opts.CommandTimeout);
        _ = await connection.PingAsync(limit.Token).ConfigureAwait(false);

        return true;
    }

    private static async Task ConnectAsync(INatsConnection connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Task? connect;
        lock (_connects)
        {
            if (!_connects.TryGetValue(connection, out connect) || connect.IsCompleted)
            {
                connect = connection.ConnectAsync().AsTask();
                // Nobody else observes the failure if every probe stopped waiting.
                _ = connect.ContinueWith(
                    static task => _ = task.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default
                );
                _connects.AddOrUpdate(connection, connect);
            }
        }

        await connect.WaitAsync(connection.Opts.ConnectTimeout, cancellationToken).ConfigureAwait(false);
    }
}
