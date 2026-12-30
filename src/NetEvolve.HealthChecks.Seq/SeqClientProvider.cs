namespace NetEvolve.HealthChecks.Seq;

using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using global::Seq.Api;
using Microsoft.Extensions.DependencyInjection;

internal sealed class SeqClientProvider : IDisposable
{
    private readonly ConcurrentDictionary<string, SeqConnection> _seqConnections = new(
        StringComparer.OrdinalIgnoreCase
    );
    private bool _disposedValue;

    internal SeqConnection GetClient(string name, SeqOptions options, IServiceProvider serviceProvider)
    {
        if (options.Mode == SeqClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<SeqConnection>()
                : serviceProvider.GetRequiredKeyedService<SeqConnection>(options.KeyedService);
        }

        lock (_seqConnections)
        {
            return _seqConnections.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    internal static SeqConnection CreateClient(SeqOptions options) =>
        options.Mode switch
        {
            SeqClientCreationMode.ServerUrl => CreateClientWithServerUrl(options),
            _ => throw new ArgumentOutOfRangeException(nameof(options), options.Mode, "The mode is not supported."),
        };

    private static SeqConnection CreateClientWithServerUrl(SeqOptions options)
    {
        ArgumentNullException.ThrowIfNull(options.ServerUrl);

        return new SeqConnection(options.ServerUrl.ToString(), options.ApiKey);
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
                foreach (var client in _seqConnections.Values)
                {
                    client.Dispose();
                }

                _seqConnections.Clear();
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
