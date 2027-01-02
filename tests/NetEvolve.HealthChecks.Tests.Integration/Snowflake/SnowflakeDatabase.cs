namespace NetEvolve.HealthChecks.Tests.Integration.Snowflake;

using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using global::Snowflake.Data.Client;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>
/// A community emulator for Snowflake. Snowflake offers no emulator of its own.
/// </summary>
public sealed class SnowflakeDatabase : IAsyncInitializer, IAsyncDisposable
{
    private const int HttpPort = 8080;

    private readonly IContainer _database = new ContainerBuilder(
        /*dockerimage*/"ghcr.io/nnnkkk7/snowflake-emulator:0.0.9"
    )
        .WithPortBinding(HttpPort, true)
        .WithLogger(NullLogger.Instance)
        .WithWaitStrategy(
            Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(HttpPort).ForPath("/api/v2/warehouses"))
        )
        .Build();

    // The emulator has no authentication, so account, user and password are placeholders.
    public string ConnectionString =>
        $"account=test;user=test;password=test;host={_database.Hostname};port={_database.GetMappedPublicPort(HttpPort)};scheme=http;db=TEST_DB;schema=PUBLIC";

    public async ValueTask DisposeAsync() => await _database.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync()
    {
        await _database.StartAsync().ConfigureAwait(false);

        // The emulator creates the database at the first login, and a login that runs at the same time fails.
        // The pool of the driver opens a second session at once, so the first login runs without the pool.
        await using var connection = new SnowflakeDbConnection($"{ConnectionString};poolingEnabled=false");
        await connection.OpenAsync().ConfigureAwait(false);
    }
}
