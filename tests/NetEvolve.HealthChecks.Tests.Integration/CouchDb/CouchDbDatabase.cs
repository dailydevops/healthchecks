namespace NetEvolve.HealthChecks.Tests.Integration.CouchDb;

using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using MyCouch;
using Testcontainers.CouchDb;

public sealed class CouchDbDatabase : IAsyncInitializer, IAsyncDisposable
{
    private const string DatabaseName = "db";

    private readonly CouchDbContainer _database = new CouchDbBuilder(
        /*dockerimage*/"couchdb:3.5.3"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    public string ConnectionString => _database.GetConnectionString();

    public async ValueTask DisposeAsync() => await _database.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync()
    {
        await _database.StartAsync().ConfigureAwait(false);

        using var client = new MyCouchClient(new DbConnectionInfo(ConnectionString, DatabaseName));
        var response = await client.Database.PutAsync().ConfigureAwait(false);

        if (!response.IsSuccess)
        {
            throw new InvalidOperationException($"Unable to create the CouchDB database: {response.StatusCode}");
        }
    }
}
