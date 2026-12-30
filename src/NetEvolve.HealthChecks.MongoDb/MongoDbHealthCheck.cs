namespace NetEvolve.HealthChecks.MongoDb;

using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(MongoDbOptions), acceptDefaultConfiguration: true)]
internal sealed partial class MongoDbHealthCheck
{
    private static readonly BsonDocument _defaultCommand = new BsonDocument("ping", 1);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        MongoDbOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The command needs the sealed class, which is also what a registered interface normally contains.
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<MongoClient>()
                ?? (MongoClient)_serviceProvider.GetRequiredService<IMongoClient>()
            : _serviceProvider.GetKeyedService<MongoClient>(options.KeyedService)
                ?? (MongoClient)_serviceProvider.GetRequiredKeyedService<IMongoClient>(options.KeyedService);

        var commandTask = options.CommandAsync.Invoke(client, cancellationToken);

        var (isTimelyResponse, result) = await commandTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The command did not return a valid result.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(MongoClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = client.GetDatabase("admin");

        _ = await database
            // Without a read preference the driver requires a primary and ignores the setting of the client.
            .RunCommandAsync<BsonDocument>(_defaultCommand, client.Settings.ReadPreference, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }
}
