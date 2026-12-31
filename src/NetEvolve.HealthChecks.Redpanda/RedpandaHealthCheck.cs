namespace NetEvolve.HealthChecks.Redpanda;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(RedpandaOptions))]
internal sealed partial class RedpandaHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, IProducer<string, string>> _producers = new(
        StringComparer.OrdinalIgnoreCase
    );
    private bool _disposedValue;

    private static readonly Message<string, string> _message = new Message<string, string>()
    {
        Key = "HealthCheck",
        Value = "HealthCheck",
    };

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        RedpandaOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var producer = GetProducer(name, options, _serviceProvider);

        bool isHealthy;
        DeliveryResult<string, string> result;
        try
        {
            (isHealthy, result) = await producer
                .ProduceAsync(options.Topic, _message, cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (KafkaException ex) when (ex.Error.IsFatal && options.Mode == ProducerHandleMode.Create)
        {
            RemoveProducer(name, producer);
            throw;
        }

        if (result.Status == PersistenceStatus.NotPersisted)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                options.Mode == ProducerHandleMode.ServiceProvider
                    ? "Message Not Persisted. The registered producer must have delivery reports enabled."
                    : "Message Not Persisted."
            );
        }

        return HealthCheckState(isHealthy, name);
    }

    private IProducer<string, string> GetProducer(
        string name,
        RedpandaOptions options,
        IServiceProvider serviceProvider
    )
    {
        if (options.Mode == ProducerHandleMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<IProducer<string, string>>()
                : serviceProvider.GetRequiredKeyedService<IProducer<string, string>>(options.KeyedService);
        }

        lock (_producers)
        {
            return _producers.GetOrAdd(name, static (_, options) => CreateProducer(options), options);
        }
    }

    /// <summary>
    /// Removes a producer after a fatal error, because it rejects every further message.
    /// </summary>
    private void RemoveProducer(string name, IProducer<string, string> producer)
    {
        // A parallel probe may already have replaced the producer, so only this instance is removed.
        if (_producers.TryRemove(KeyValuePair.Create(name, producer)))
        {
            using (producer)
            {
                // Completes the pending messages of parallel probes, they would wait forever otherwise.
                _ = producer.Flush(TimeSpan.FromSeconds(5));
            }
        }
    }

    private static IProducer<string, string> CreateProducer(RedpandaOptions options) =>
        new ProducerBuilder<string, string>(CreateConfiguration(options)).Build();

    internal static ProducerConfig CreateConfiguration(RedpandaOptions options)
    {
        // Only the delivery report confirms that a broker received the message.
        // The entries are copied, because the constructors of the configuration share them with the original.
        var configuration = new ProducerConfig(options.Configuration.ToDictionary(x => x.Key, x => x.Value))
        {
            EnableDeliveryReports = true,
        };

        // By default, the producer keeps an undelivered message for 5 minutes, long after the probe has ended.
        // The client accepts the setting under two names.
        if (
            options.Timeout != Timeout.Infinite
            && !configuration.Any(x => x.Key is "message.timeout.ms" or "delivery.timeout.ms")
        )
        {
            configuration.MessageTimeoutMs = Math.Max(options.Timeout, 30_000);
        }

        return configuration;
    }

    [SuppressMessage(
        "Blocker Code Smell",
        "S2953:Methods named \"Dispose\" should implement \"IDisposable.Dispose\"",
        Justification = "As designed."
    )]
    private void Dispose(bool disposing)
    {
        if (!_disposedValue)
        {
            if (disposing)
            {
                _ = Parallel.ForEach(_producers.Values, producer => producer.Dispose());
                _producers.Clear();
            }
            _disposedValue = true;
        }
    }

    void IDisposable.Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
