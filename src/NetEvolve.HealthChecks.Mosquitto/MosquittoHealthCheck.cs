namespace NetEvolve.HealthChecks.Mosquitto;

using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MQTTnet;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

/// <summary>
/// Health check implementation for Mosquitto, using the <c>MQTTnet</c> package.
/// </summary>
[ConfigurableHealthCheck(typeof(MosquittoOptions), acceptDefaultConfiguration: true)]
internal sealed partial class MosquittoHealthCheck
{
    // Every ping postpones the keep-alive of the client, which detects a dead connection. So probes share a pending one.
    private static readonly ConditionalWeakTable<IMqttClient, Task> _pings = [];

    /// <inheritdoc />
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        MosquittoOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<IMqttClient>()
            : _serviceProvider.GetRequiredKeyedService<IMqttClient>(options.KeyedService);

        if (!client.IsConnected)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Mosquitto health check failed.");
        }

        var (isTimelyResponse, _) = await PingAsync(client, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<bool> PingAsync(IMqttClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Task? ping;
        lock (_pings)
        {
            if (!_pings.TryGetValue(client, out ping) || ping.IsCompleted)
            {
                // The client applies its own timeout only without a cancelable token.
                ping = client.PingAsync(CancellationToken.None);
                // Nobody else observes the failure if every probe stopped waiting.
                _ = ping.ContinueWith(
                    static task => _ = task.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default
                );
                _pings.AddOrUpdate(client, ping);
            }
        }

        await ping.WaitAsync(cancellationToken).ConfigureAwait(false);

        return true;
    }
}
