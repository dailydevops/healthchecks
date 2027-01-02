namespace NetEvolve.HealthChecks.Tests.Integration.Snowflake;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Snowflake;

[TestGroup(nameof(Snowflake))]
[TestGroup("Z03TestGroup")]
[ClassDataSource<SnowflakeDatabase>(Shared = SharedType.PerClass)]
public sealed class SnowflakeHealthCheckTests : HealthCheckTestBase
{
    private readonly SnowflakeDatabase _database;

    public SnowflakeHealthCheckTests(SnowflakeDatabase database) => _database = database;

    [Test]
    public async Task AddSnowflake_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSnowflake("TestContainerHealthy", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSnowflake_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSnowflake("TestContainerDegraded", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSnowflake_UseOptions_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSnowflake("TestContainerUnhealthy", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Command = "THIS IS NOT SQL;";
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSnowflake_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSnowflake("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:Snowflake:TestContainerHealthy:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:Snowflake:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSnowflake_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSnowflake("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:Snowflake:TestContainerDegraded:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:Snowflake:TestContainerDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSnowflake_UseConfiguration_ConnectionStringEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSnowflake("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:Snowflake:TestNoValues:ConnectionString", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSnowflake_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSnowflake("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:Snowflake:TestNoValues:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:Snowflake:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
