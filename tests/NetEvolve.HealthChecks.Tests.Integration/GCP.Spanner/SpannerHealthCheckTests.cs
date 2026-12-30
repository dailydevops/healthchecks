namespace NetEvolve.HealthChecks.Tests.Integration.GCP.Spanner;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.Spanner;

[TestGroup($"{nameof(GCP)}.{nameof(Spanner)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<SpannerEmulator>(Shared = SharedType.PerClass)]
public class SpannerHealthCheckTests : HealthCheckTestBase
{
    private readonly SpannerEmulator _database;

    public SpannerHealthCheckTests(SpannerEmulator database) => _database = database;

    [Test]
    public async Task AddSpanner_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSpanner("TestContainerHealthy", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSpanner_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSpanner("TestContainerDegraded", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSpanner_UseOptions_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSpanner("TestContainerUnhealthy", options =>
                {
                    options.ConnectionString = _database.ConnectionString;
                    options.Command = "SELECT invalid";
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSpanner_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSpanner("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:GCP:Spanner:TestContainerHealthy:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:GCP:Spanner:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSpanner_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSpanner("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:GCP:Spanner:TestContainerDegraded:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:GCP:Spanner:TestContainerDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSpanner_UseConfiguration_ConnectionStringEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSpanner("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:GCP:Spanner:TestNoValues:ConnectionString", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSpanner_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSpanner("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:GCP:Spanner:TestNoValues:ConnectionString", _database.ConnectionString },
                    { "HealthChecks:GCP:Spanner:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
