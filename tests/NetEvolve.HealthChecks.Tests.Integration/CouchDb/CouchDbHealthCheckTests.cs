namespace NetEvolve.HealthChecks.Tests.Integration.CouchDb;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.CouchDb;

[ClassDataSource<CouchDbDatabase>(Shared = SharedType.PerClass)]
[TestGroup(nameof(CouchDb))]
[TestGroup("Z04TestGroup")]
public class CouchDbHealthCheckTests : HealthCheckTestBase
{
    private readonly CouchDbDatabase _database;

    public CouchDbHealthCheckTests(CouchDbDatabase database) => _database = database;

    [Test]
    public async Task AddCouchDb_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddCouchDb("TestContainerHealthy", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.DatabaseName = "db";
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddCouchDb_UseOptionsDoubleRegistered_Healthy() =>
        await Assert.ThrowsAsync<ArgumentException>("name", async () =>
            await RunAndVerify(
                healthChecks => healthChecks.AddCouchDb("TestContainerHealthy").AddCouchDb("TestContainerHealthy"),
                HealthStatus.Healthy
            )
        );

    [Test]
    public async Task AddCouchDb_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddCouchDb("TestContainerDegraded", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.DatabaseName = "db";
                    options.CommandAsync = async (client, databaseName, cancellationToken) =>
                    {
                        await Task.Delay(1000, cancellationToken);
                        _ = await client.ExistsAsync(databaseName, cancellationToken).ConfigureAwait(false);

                        return true;
                    };
                    options.Timeout = 0;
                }), HealthStatus.Degraded, cancellationToken: cancellationToken);

    [Test]
    public async Task AddCouchDb_UseOptions_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
#pragma warning disable S5332 // Using clear-text protocols is insecure
                _ = healthChecks.AddCouchDb("TestContainerUnhealthy", options =>
                {
                    options.ConnectionString = "http://invalid:5984";
                    options.DatabaseName = "db";
                    options.Timeout = 10000;
                });
#pragma warning restore S5332 // Using clear-text protocols is insecure
            },
            HealthStatus.Unhealthy,
            clearJToken: RemoveMessages,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddCouchDb_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCouchDb("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:CouchDb:TestContainerHealthy:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:CouchDb:TestContainerHealthy:DatabaseName", "db" },
                    { "HealthChecks:CouchDb:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddCouchDb_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCouchDb("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:CouchDb:TestContainerDegraded:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:CouchDb:TestContainerDegraded:DatabaseName", "db" },
                    { "HealthChecks:CouchDb:TestContainerDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddCouchDb_UseConfiguration_ConnectionStringEmpty_ShouldThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCouchDb("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:CouchDb:TestNoValues:ConnectionString", "" },
                    { "HealthChecks:CouchDb:TestNoValues:DatabaseName", "db" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddCouchDb_UseConfiguration_TimeoutMinusTwo_ShouldThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCouchDb("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:CouchDb:TestNoValues:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:CouchDb:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    // The messages of name resolution errors differ between operating systems.
    private static Argon.JToken? RemoveMessages(Argon.JToken? token)
    {
        var exception = token?["results"]?[0]?["exception"];
        exception?["message"]?.Parent?.Remove();
        exception?["innerExceptions"]?.Parent?.Remove();
        return token;
    }
}
