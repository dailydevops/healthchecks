namespace NetEvolve.HealthChecks.Apache.Pulsar;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DotPulsar;
using DotPulsar.Abstractions;
using DotPulsar.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

/// <summary>
/// Health check implementation for Pulsar, using the <c>DotPulsar</c> package.
/// </summary>
[ConfigurableHealthCheck(typeof(PulsarOptions), acceptDefaultConfiguration: true)]
internal sealed partial class PulsarHealthCheck
{
    // An answer after the timeout, but within this period, is reported as degraded.
    private static readonly TimeSpan _gracePeriod = TimeSpan.FromSeconds(10);

    /// <inheritdoc />
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        PulsarOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<IPulsarClient>()
            : _serviceProvider.GetRequiredKeyedService<IPulsarClient>(options.KeyedService);

        // The client retries for as long as the broker is unreachable, so the probe needs its own deadline.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (options.Timeout != Timeout.Infinite)
        {
            deadline.CancelAfter(TimeSpan.FromMilliseconds(options.Timeout) + _gracePeriod);
        }

        bool isTimelyResponse;
        try
        {
            (isTimelyResponse, _) = await GetLastMessageIdsAsync(client, options.Topic, deadline.Token)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The broker did not respond in time.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<IEnumerable<MessageId>> GetLastMessageIdsAsync(
        IPulsarClient client,
        string topic,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var reader = client.NewReader(Schema.String).Topic(topic).StartMessageId(MessageId.Earliest).Create();
        await using (reader.ConfigureAwait(false))
        {
            // The reader connects in the background. A request before that would only be repeated after three seconds.
            _ = await reader.State.OnStateChangeTo(ReaderState.Connected, cancellationToken).ConfigureAwait(false);

            // Needs an answer of the broker, or throws the cause if the reader has faulted.
            return await reader.GetLastMessageIds(cancellationToken).ConfigureAwait(false);
        }
    }
}
