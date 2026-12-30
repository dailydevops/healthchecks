namespace NetEvolve.HealthChecks.Ollama;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using OllamaSharp;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(OllamaOptions), acceptDefaultConfiguration: true)]
internal sealed partial class OllamaHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, OllamaApiClient> _clients = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposedValue;

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        OllamaOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        var (isTimelyResponse, isRunning) = await client
            .IsRunningAsync(cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isRunning)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Ollama service is not running.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private OllamaApiClient GetClient(string name, OllamaOptions options)
    {
        if (options.ClientMode == ClientMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<OllamaApiClient>()
                : _serviceProvider.GetRequiredKeyedService<OllamaApiClient>(options.KeyedService);
        }

        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => new OllamaApiClient(options.Uri!), options);
        }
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
                _ = Parallel.ForEach(_clients.Values, client => client.Dispose());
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
