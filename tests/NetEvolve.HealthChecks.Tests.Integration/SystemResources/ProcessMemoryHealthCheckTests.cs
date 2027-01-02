namespace NetEvolve.HealthChecks.Tests.Integration.SystemResources;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SystemResources;

[TestGroup(nameof(SystemResources))]
[TestGroup("Z03TestGroup")]
public class ProcessMemoryHealthCheckTests : HealthCheckTestBase
{
    // More than any process uses.
    private const long Unreachable = long.MaxValue;

    [Test]
    public async Task AddProcessMemory_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddProcessMemory("TestHealthy", options =>
                {
                    options.DegradedAboveMegabytes = Unreachable - 1;
                    options.UnhealthyAboveMegabytes = Unreachable;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddProcessMemory_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                // The test process uses more than 1 MB.
                _ = healthChecks.AddProcessMemory("TestDegraded", options =>
                {
                    options.DegradedAboveMegabytes = 1;
                    options.UnhealthyAboveMegabytes = Unreachable;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Degraded,
            clearJToken: MeasuredValues.Clear,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddProcessMemory_UseOptions_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddProcessMemory("TestUnhealthy", options =>
                {
                    options.UnhealthyAboveMegabytes = 1;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            clearJToken: MeasuredValues.Clear,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddProcessMemory_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddProcessMemory("TestHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:ProcessMemory:TestHealthy:UnhealthyAboveMegabytes", $"{Unreachable}" },
                    { "HealthChecks:ProcessMemory:TestHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddProcessMemory_UseConfiguration_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddProcessMemory("TestUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:ProcessMemory:TestUnhealthy:UnhealthyAboveMegabytes", "1" },
                    { "HealthChecks:ProcessMemory:TestUnhealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            clearJToken: MeasuredValues.Clear,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddProcessMemory_UseConfiguration_NoThreshold_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddProcessMemory("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:ProcessMemory:TestNoValues:Timeout", "1000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
