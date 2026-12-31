namespace NetEvolve.HealthChecks.Garnet;

using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using global::Garnet.client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(GarnetOptions), acceptDefaultConfiguration: true)]
internal sealed partial class GarnetHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, GarnetClient> _clients = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConditionalWeakTable<GarnetClient, SemaphoreSlim> _connectLocks = new();
    private bool _disposedValue;

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        GarnetOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var connection = GetConnection(name, options, _serviceProvider);

        var (isTimelyResponse, result) = await ConnectAndPingAsync(connection, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(result) || !result.Equals("pong", StringComparison.OrdinalIgnoreCase))
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                "The ping operation did not return the expected response."
            );
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private async Task<string> ConnectAndPingAsync(GarnetClient connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await EnsureConnectedAsync(connection, cancellationToken).ConfigureAwait(false);

        return await connection.PingAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureConnectedAsync(GarnetClient connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Probes can share a client, which counts as connected before its handshake is complete.
        var connectLock = _connectLocks.GetValue(connection, static _ => new SemaphoreSlim(1, 1));
        await connectLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!connection.IsConnected)
            {
                // Only ReconnectAsync resets the reply tracking of the client. It is valid for the first connect too.
                await connection.ReconnectAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _ = connectLock.Release();
        }
    }

    private GarnetClient GetConnection(string name, GarnetOptions options, IServiceProvider serviceProvider)
    {
        if (options.Mode == ConnectionHandleMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<GarnetClient>()
                : serviceProvider.GetRequiredKeyedService<GarnetClient>(options.KeyedService);
        }

        lock (_clients)
        {
            // The client disposes itself on some connection errors and cannot be used again afterwards.
            if (_clients.TryGetValue(name, out var client) && client.Disposed)
            {
                _ = _clients.TryRemove(name, out _);
            }

            return _clients.GetOrAdd(
                name,
                static (_, options) =>
                {
                    EndPoint endpoint = IPAddress.TryParse(options.Hostname!, out var ipAddress)
                        ? new IPEndPoint(ipAddress, options.Port)
                        : new DnsEndPoint(options.Hostname!, options.Port);

                    return new GarnetClient(endpoint);
                },
                options
            );
        }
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
                _ = Parallel.ForEach(_clients.Values, clients => clients.Dispose());
                _clients.Clear();
            }
            _disposedValue = true;
        }
    }

    void IDisposable.Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
