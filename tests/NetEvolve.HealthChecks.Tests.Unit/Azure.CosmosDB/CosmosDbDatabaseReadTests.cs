namespace NetEvolve.HealthChecks.Tests.Unit.Azure.CosmosDB;

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.CosmosDB;

[TestGroup($"{nameof(Azure)}.{nameof(CosmosDB)}")]
public sealed class CosmosDbDatabaseReadTests
{
    private const string AccountJson = """
        {
          "id": "unit-test",
          "_rid": "unit-test.documents.azure.com",
          "writableLocations": [
            { "name": "West Europe", "databaseAccountEndpoint": "https://unit-test.documents.azure.com:443/" }
          ],
          "readableLocations": [
            { "name": "West Europe", "databaseAccountEndpoint": "https://unit-test.documents.azure.com:443/" }
          ],
          "enableMultipleWriteLocations": false,
          "userReplicationPolicy": { "asyncReplication": false, "minReplicaSetSize": 3, "maxReplicasetSize": 4 },
          "userConsistencyPolicy": { "defaultConsistencyLevel": "Session" },
          "systemReplicationPolicy": { "minReplicaSetSize": 3, "maxReplicasetSize": 4 },
          "readPolicy": { "primaryReadCoefficient": 1, "secondaryReadCoefficient": 1 },
          "queryEngineConfiguration": "{}"
        }
        """;

    [Test]
    [Timeout(15_000)]
    [Arguments(HttpStatusCode.Forbidden, "test: Unexpected error.", true)]
    [Arguments(HttpStatusCode.NotFound, "test: Database `test-database` does not exist.", false)]
    public async Task CheckHealthAsync_WhenDatabaseReadFails_ShouldReportCause(
        HttpStatusCode databaseStatus,
        string expectedDescription,
        bool hasException,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new DatabaseStatusHandler(databaseStatus);
        using var httpClient = new HttpClient(handler);
        var services = CreateServices();
        _ = services
            .AddHealthChecks()
            .AddCosmosDbAvailability("test", options =>
            {
                options.Mode = CosmosDbClientCreationMode.AccountKey;
                options.AccountEndpoint = new Uri("https://unit-test.documents.azure.com");
                options.AccountKey = Convert.ToBase64String(Encoding.UTF8.GetBytes("unit-test-key"));
                options.DatabaseId = "test-database";
                options.Timeout = Timeout.Infinite;
                options.ClientConfiguration = clientOptions =>
                {
                    clientOptions.ConnectionMode = ConnectionMode.Gateway;
                    clientOptions.HttpClientFactory = () => httpClient;
                };
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);
        var entry = report.Entries["test"];

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(handler.DatabaseWasRead).IsTrue();
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Description).IsEqualTo(expectedDescription);
            _ = await Assert.That(entry.Exception is not null).IsEqualTo(hasException);
        }
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        return services;
    }

    private sealed class DatabaseStatusHandler(HttpStatusCode databaseStatus) : HttpMessageHandler
    {
        public bool DatabaseWasRead { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            var path = request.RequestUri!.AbsolutePath;
            var isDatabase = path.Contains("/dbs/", StringComparison.Ordinal);
            DatabaseWasRead |= isDatabase;

            var (status, json) = (isDatabase, path) switch
            {
                (true, _) => (databaseStatus, """{ "code": "Simulated", "message": "Simulated." }"""),
                (_, "/") => (HttpStatusCode.OK, AccountJson),
                _ => (HttpStatusCode.NotFound, "{}"),
            };

            return Task.FromResult(
                new HttpResponseMessage(status)
                {
                    RequestMessage = request,
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                }
            );
        }
    }
}
