namespace NetEvolve.HealthChecks.Tests.Integration.JanusGraph;

using System.Threading.Tasks;
using Gremlin.Net.Driver;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.JanusGraph;

public sealed class JanusGraphDatabase : IAsyncInitializer, IAsyncDisposable
{
    private readonly JanusGraphContainer _database = new JanusGraphBuilder(
        /*dockerimage*/"janusgraph/janusgraph:1.2.0-20261011-174708.8899de0"
    )
        .WithLogger(NullLogger.Instance)
        // The image reserves a heap of 4 GB. The test run starts one container per target framework at the same time,
        // which uses up the memory of the GitHub-hosted runners.
        .WithEnvironment("JAVA_OPTIONS", "-Xms256m -Xmx512m")
        // Recommended for production, the server rejects traversals that need a graph scan.
        .WithEnvironment("janusgraph.query.force-index", "true")
        .Build();

    public GremlinServer Server =>
        new GremlinServer(_database.Hostname, _database.GetMappedPublicPort(JanusGraphBuilder.JanusGraphPort));

    public async ValueTask DisposeAsync() => await _database.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync() => await _database.StartAsync().ConfigureAwait(false);
}
