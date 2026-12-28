namespace NetEvolve.HealthChecks.Seq;

using System;
using System.Collections.Concurrent;
using global::Seq.Api;
using Microsoft.Extensions.DependencyInjection;

internal sealed class SeqClientProvider
{
    private readonly ConcurrentDictionary<string, SeqConnection> _seqConnections = new(
        StringComparer.OrdinalIgnoreCase
    );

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
}
