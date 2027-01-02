namespace NetEvolve.HealthChecks.Grpc;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::Grpc.Core;
using global::Grpc.Health.V1;
using global::Grpc.Net.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(GrpcOptions), acceptDefaultConfiguration: true)]
internal sealed partial class GrpcHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, GrpcChannel> _channels = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposedValue;

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        GrpcOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        try
        {
            var (isTimelyResponse, response) = await client
                .CheckAsync(
                    new HealthCheckRequest { Service = options.ServiceName ?? string.Empty },
                    cancellationToken: cancellationToken
                )
                .ResponseAsync.WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            if (response.Status != HealthCheckResponse.Types.ServingStatus.Serving)
            {
                return HealthCheckUnhealthy(failureStatus, name, $"Unexpected serving status: {response.Status}.");
            }

            return HealthCheckState(isTimelyResponse, name);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            // The protocol answers with this status code for a service name that the server does not know.
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"The service `{options.ServiceName}` is not known to the server."
            );
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unimplemented)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                "The server does not implement the gRPC health checking protocol."
            );
        }
    }

    private Health.HealthClient GetClient(string name, GrpcOptions options)
    {
        if (options.ClientMode == ClientMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<Health.HealthClient>()
                : _serviceProvider.GetRequiredKeyedService<Health.HealthClient>(options.KeyedService);
        }

        GrpcChannel channel;

        // GetOrAdd alone can run the factory concurrently and would create surplus channels.
        lock (_channels)
        {
            channel = _channels.GetOrAdd(
                name,
                static (_, options) => GrpcChannel.ForAddress(options.Address!),
                options
            );
        }

        // The client is a thin wrapper, the channel holds the connection.
        return new Health.HealthClient(channel);
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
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
                foreach (var channel in _channels.Values)
                {
                    channel.Dispose();
                }

                _channels.Clear();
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
