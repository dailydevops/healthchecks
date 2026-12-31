namespace NetEvolve.HealthChecks.Tests.Integration.CouchDb;

using System;
using System.Threading.Tasks;
using CouchDB.Driver;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.CouchDb;

public sealed class CouchDbDatabase : IAsyncInitializer, IAsyncDisposable
{
    private const string DatabaseName = "db";

    private readonly CouchDbContainer _database = new CouchDbBuilder(
        /*dockerimage*/"couchdb:3.5.4"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    public string ConnectionString => _database.GetConnectionString();

    public async ValueTask DisposeAsync() => await _database.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync()
    {
        await _database.StartAsync().ConfigureAwait(false);

        // The client requires credentials separately, the container connection string contains them.
        var endpoint = new UriBuilder(ConnectionString);
        var credentials = new BasicCredentials(endpoint.UserName, endpoint.Password);
        endpoint.UserName = endpoint.Password = string.Empty;

        await using var client = new CouchClient(endpoint.Uri.AbsoluteUri, credentials);
        _ = await client.CreateDatabaseAsync<object>(DatabaseName).ConfigureAwait(false);
    }
}
