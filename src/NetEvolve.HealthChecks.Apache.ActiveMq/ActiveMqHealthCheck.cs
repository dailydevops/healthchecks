namespace NetEvolve.HealthChecks.Apache.ActiveMq;

using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::Apache.NMS.ActiveMQ;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ActiveMqOptions))]
internal sealed partial class ActiveMqHealthCheck
{
    private readonly ConcurrentDictionary<string, ConnectionFactory> _factories = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        ActiveMqOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The client connects, negotiates and disposes synchronously, even in its asynchronous methods.
        // The connection is therefore only used on the worker, which a canceled probe leaves behind.
        var (isTimelyResponse, isStarted) = await Task.Run(() => TryStartConnection(options), cancellationToken)
            .WaitAsync(cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isStarted)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Unable to start ActiveMQ connection.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private bool TryStartConnection(ActiveMqOptions options)
    {
        var factory = _factories.GetOrAdd(options.BrokerAddress!, static brokerAddress => new ConnectionFactory(
            brokerAddress
        ));

        using var client =
            options.Username is null && options.Password is null
                ? factory.CreateConnection()
                : factory.CreateConnection(options.Username, options.Password);

        client.Start();

        return client.IsStarted;
    }
}
