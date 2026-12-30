namespace NetEvolve.HealthChecks.Tests.Integration.MySql;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.MySql;

[TestGroup(nameof(MySql))]
[TestGroup("Z00TestGroup")]
[ClassDataSource<MySqlDatabase>(Shared = SharedType.PerClass)]
public class MySqlHealthCheckTests : HealthCheckTestBase
{
    private readonly MySqlDatabase _database;

    public MySqlHealthCheckTests(MySqlDatabase database) => _database = database;

    [Test]
    public async Task AddMySql_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddMySql("TestContainerHealthy", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddMySql_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddMySql("TestContainerDegraded", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Command = "SELECT 1; DO SLEEP(1);";
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddMySql_UseOptions_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddMySql("TestContainerUnhealthy", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Command = "SIGNAL SQLSTATE '45001' SET MESSAGE_TEXT = 'This is a test.';";
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddMySql_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddMySql("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:MySql:TestContainerHealthy:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:MySql:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddMySql_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddMySql("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:MySql:TestContainerDegraded:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:MySql:TestContainerDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddMySql_UseConfiguration_ConnectionStringEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddMySql("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:MySql:TestNoValues:ConnectionString", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddMySql_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddMySql("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:MySql:TestNoValues:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:MySql:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddMySql_WhenServerFreezes_ShouldReturnUnhealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange, the database of the class is shared and must not be paused
        await using var database = new MySqlDatabase();
        await database.InitializeAsync();
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddMySql("TestContainerFrozen", options =>
            {
                options.ConnectionString =
                    $"{database.ConnectionString.TrimEnd(';')};Pooling=true;Connection Timeout=5";
                options.Timeout = 5000;
            });
        await using var provider = services.BuildServiceProvider();
        var service = provider.GetRequiredService<HealthCheckService>();
        var before = await service.CheckHealthAsync(cancellationToken);

        // Act, the pooled connection is still open, but the server does not answer anymore
        await database.PauseAsync(cancellationToken);
        HealthReport frozen;
        try
        {
            frozen = await service
                .CheckHealthAsync(cancellationToken)
                .WaitAsync(TimeSpan.FromSeconds(20), cancellationToken);
        }
        finally
        {
            await database.UnpauseAsync(CancellationToken.None);
        }

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(before.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(frozen.Status).IsEqualTo(HealthStatus.Unhealthy);
        }
    }
}
