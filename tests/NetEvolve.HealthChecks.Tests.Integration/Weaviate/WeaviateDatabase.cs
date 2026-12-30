namespace NetEvolve.HealthChecks.Tests.Integration.Weaviate;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Weaviate.Client;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.Weaviate;
using TUnit.Core.Interfaces;

public sealed class WeaviateDatabase : IAsyncInitializer, IAsyncDisposable
{
    private readonly WeaviateContainer _container = new WeaviateBuilder(
        /*dockerimage*/"semitechnologies/weaviate:1.26.14"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    public WeaviateClient Client { get; private set; } = default!;

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        await _container.DisposeAsync().ConfigureAwait(false);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        Client = await WeaviateClientBuilder
            .Local(
                hostname: _container.Hostname,
                restPort: _container.GetMappedPublicPort(WeaviateBuilder.WeaviateHttpPort),
                grpcPort: _container.GetMappedPublicPort(WeaviateBuilder.WeaviateGrpcPort)
            )
            .BuildAsync()
            .ConfigureAwait(false);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _container.StopAsync(cancellationToken);
    }
}
