namespace NetEvolve.HealthChecks.Apache.RocketMQ;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Org.Apache.Rocketmq;
using SourceGenerator.Attributes;

/// <summary>
/// Health check implementation for Apache RocketMQ, using the <c>RocketMQ.Client</c> package.
/// </summary>
[ConfigurableHealthCheck(typeof(RocketMQOptions))]
internal sealed partial class RocketMQHealthCheck : IAsyncDisposable, IDisposable
{
    private static readonly TimeSpan _creationBackOff = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<string, Task<Producer>> _producers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> _creationTimestamps = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        RocketMQOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (isTimelyResponse, sendReceipt) = await SendAsync(name, options, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (sendReceipt is null)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Failed to send health check message to RocketMQ.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private static ClientConfig BuildClientConfig(RocketMQOptions options)
    {
        var builder = new ClientConfig.Builder().SetEndpoints(options.Endpoint!).EnableSsl(options.EnableSsl);

        if (!options.EnableSsl)
        {
            // The RocketMQ gRPC client relies on plain HTTP/2 (h2c) when TLS is disabled, which
            // .NET's SocketsHttpHandler doesn't allow unless explicitly opted into.
            AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
        }

        if (options.AccessKey is not null && options.AccessSecret is not null)
        {
            _ = builder.SetCredentialsProvider(
                new StaticSessionCredentialsProvider(options.AccessKey, options.AccessSecret)
            );
        }

        return builder.Build();
    }

    private async Task<ISendReceipt?> SendAsync(
        string name,
        RocketMQOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A cancelled probe stops waiting, the creation continues and is reused by the next one.
        var producer = await GetProducerAsync(name, options).WaitAsync(cancellationToken).ConfigureAwait(false);

        var message = new Message.Builder()
            .SetTopic(options.Topic!)
            .SetBody(Encoding.UTF8.GetBytes("healthcheck"))
            .Build();

        return await producer.Send(message).WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private Task<Producer> GetProducerAsync(string name, RocketMQOptions options)
    {
        var timeProvider = (TimeProvider?)_serviceProvider.GetService(typeof(TimeProvider)) ?? TimeProvider.System;

        lock (_producers)
        {
            // The client library leaks the resources of a failed creation, so it must not be repeated on every probe.
            if (
                !_producers.TryGetValue(name, out var producer)
                || (
                    (producer.IsFaulted || producer.IsCanceled)
                    && timeProvider.GetElapsedTime(_creationTimestamps[name]) >= _creationBackOff
                )
            )
            {
                _creationTimestamps[name] = timeProvider.GetTimestamp();
                _producers[name] = producer = CreateProducerAsync(options);
            }

            return producer;
        }
    }

    private static async Task<Producer> CreateProducerAsync(RocketMQOptions options) =>
        await new Producer.Builder()
            .SetClientConfig(BuildClientConfig(options))
            .SetTopics(options.Topic!)
            .Build()
            .ConfigureAwait(false);

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        foreach (var name in _producers.Keys)
        {
            if (!_producers.TryRemove(name, out var producer))
            {
                continue;
            }

            try
            {
                await (await producer.ConfigureAwait(false)).DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception) when (producer.IsFaulted || producer.IsCanceled)
            {
                // The creation failed, so there is no producer to dispose.
            }
        }
    }

#pragma warning disable VSTHRD002 // Required for service providers which are disposed synchronously
    void IDisposable.Dispose() => ((IAsyncDisposable)this).DisposeAsync().AsTask().GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
}
