namespace NetEvolve.HealthChecks.Tests.Integration.DuckDB;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using global::DuckDB.NET.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.DuckDB;

[TestGroup(nameof(DuckDB))]
[TestGroup("Z01TestGroup")]
public class DuckDBHealthCheckTests : HealthCheckTestBase
{
    private const string ConnectionString = "Data Source=:memory:";

    [Test]
    public async Task AddDuckDB_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDuckDB("TestContainerHealthy", options =>
                {
                    options.ConnectionString = ConnectionString;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDuckDB_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDuckDB("TestContainerDegraded", options =>
                {
                    options.ConnectionString = ConnectionString;
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDuckDB_UseOptions_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDuckDB("TestContainerUnhealthy", options =>
                {
                    options.ConnectionString = ConnectionString;
                    options.Command = "SELECT 1 = `1`";
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDuckDB_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDuckDB("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:DuckDB:TestContainerHealthy:ConnectionString", ConnectionString },
                    { "HealthChecks:DuckDB:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDuckDB_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDuckDB("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:DuckDB:TestContainerDegraded:ConnectionString", ConnectionString },
                    { "HealthChecks:DuckDB:TestContainerDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDuckDB_UseConfiguration_ConnectionStringEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDuckDB("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:DuckDB:TestNoValues:ConnectionString", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDuckDB_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDuckDB("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:DuckDB:TestNoValues:ConnectionString", ConnectionString },
                    { "HealthChecks:DuckDB:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    [Arguments(true, HealthStatus.Healthy)]
    [Arguments(false, HealthStatus.Unhealthy)]
    public async Task AddDuckDB_WhenDatabaseFileIsUsed_ShouldNotCreateFile(
        bool exists,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var directory = Directory.CreateTempSubdirectory("healthchecks-");
        try
        {
            var connectionString = $"Data Source={Path.Combine(directory.FullName, "test.duckdb")}";
            if (exists)
            {
                await using var connection = new DuckDBConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
            }

            var services = new ServiceCollection();
            _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
            _ = services
                .AddHealthChecks()
                .AddDuckDB("Test", options =>
                {
                    options.ConnectionString = connectionString;
                    options.Timeout = Timeout.Infinite;
                });
            await using var provider = services.BuildServiceProvider();

            // Act
            var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

            // Assert
            using (Assert.Multiple())
            {
                _ = await Assert.That(report.Status).IsEqualTo(expected);
                _ = await Assert.That(directory.EnumerateFiles().Any()).IsEqualTo(exists);
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    [Arguments("C:/healthchecks-missing/missing.duckdb", true)]
    [Arguments("~/healthchecks-missing/missing.duckdb", false)]
    public async Task AddDuckDB_WhenDataSourceIsUnavailable_ShouldOnlyCheckPlainPaths(
        string dataSource,
        bool isFileChecked,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddDuckDB("Test", options => options.ConnectionString = $"Data Source={dataSource}");
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert, the type of the exception tells whether the health check or DuckDB rejected the path
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(report.Entries["Test"].Exception is FileNotFoundException).IsEqualTo(isFileChecked);
        }
    }
}
