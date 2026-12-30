namespace NetEvolve.HealthChecks.RabbitMQ;

using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using global::RabbitMQ.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

/// <summary>
/// Health check implementation for RabbitMQ, using the <c>RabbitMQ.Client</c> package.
/// </summary>
[ConfigurableHealthCheck(typeof(RabbitMQOptions), acceptDefaultConfiguration: true)]
internal sealed partial class RabbitMQHealthCheck
{
    // A canceled or abandoned creation would leak the channel. So it always runs to its end and probes share it.
    private static readonly ConditionalWeakTable<IConnection, Task<(bool IsOpen, Task Disposal)>> _channels = [];

    /// <inheritdoc />
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        RabbitMQOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<IConnection>()
            : _serviceProvider.GetRequiredKeyedService<IConnection>(options.KeyedService);

        var (isTimelyResponse, (isOpen, disposal)) = await ProbeChannelAsync(client, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        await disposal.WaitAsync(cancellationToken).ConfigureAwait(false);

        if (!isOpen)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Failed to create a channel to RabbitMQ.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<(bool IsOpen, Task Disposal)> ProbeChannelAsync(
        IConnection connection,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        Task<(bool IsOpen, Task Disposal)>? channel;
        lock (_channels)
        {
            if (!_channels.TryGetValue(connection, out channel) || channel.IsCompleted)
            {
                // The client limits the call with its `ContinuationTimeout`.
                channel = OpenAndDisposeChannelAsync(connection, CancellationToken.None);
                // Nobody else observes the failure if every probe stopped waiting.
                _ = channel.ContinueWith(
                    static task => _ = task.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default
                );
                _channels.AddOrUpdate(connection, channel);
            }
        }

        return await channel.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<(bool IsOpen, Task Disposal)> OpenAndDisposeChannelAsync(
        IConnection connection,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        var isOpen = channel.IsOpen;

        // The disposal is not part of the measured time.
        return (isOpen, channel.DisposeAsync().AsTask());
    }
}
