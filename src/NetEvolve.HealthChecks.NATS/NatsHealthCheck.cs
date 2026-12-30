namespace NetEvolve.HealthChecks.NATS;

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

        if (connection.ConnectionState == NatsConnectionState.Closed)
        {
            // The client connects on first use. With `RetryOnInitialConnect` it would try that forever.
            await connection
                .ConnectAsync()
                .AsTask()
                .WaitAsync(connection.Opts.ConnectTimeout, cancellationToken)
                .ConfigureAwait(false);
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
}
