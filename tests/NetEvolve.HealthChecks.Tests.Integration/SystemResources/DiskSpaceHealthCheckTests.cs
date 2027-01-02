namespace NetEvolve.HealthChecks.Tests.Integration.SystemResources;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SystemResources;

[TestGroup(nameof(SystemResources))]
[TestGroup("Z03TestGroup")]
public class DiskSpaceHealthCheckTests : HealthCheckTestBase
{
    // More than any drive has.
    private const long Unreachable = long.MaxValue;

    // A directory on the drive of the tests, not the root of the drive.
    private static readonly string Root = AppContext.BaseDirectory;

    [Test]
    public async Task AddDiskSpace_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDiskSpace("TestHealthy", options =>
                {
                    options.Path = Root;
                    options.DegradedBelowMegabytes = 2;
                    options.UnhealthyBelowMegabytes = 1;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDiskSpace_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDiskSpace("TestDegraded", options =>
                {
                    options.Path = Root;
                    options.DegradedBelowMegabytes = Unreachable;
                    options.UnhealthyBelowMegabytes = 1;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Degraded,
            clearJToken: MeasuredValues.Clear,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDiskSpace_UseOptions_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDiskSpace("TestUnhealthy", options =>
                {
                    options.Path = Root;
                    options.UnhealthyBelowMegabytes = Unreachable;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            clearJToken: MeasuredValues.Clear,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDiskSpace_UseOptions_WhenDriveDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDiskSpace("TestMissingDriveUnhealthy", options =>
                {
                    options.Path = GetMissingPath();
                    options.UnhealthyBelowMegabytes = 1;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDiskSpace_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDiskSpace("TestHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:DiskSpace:TestHealthy:Path", Root },
                    { "HealthChecks:DiskSpace:TestHealthy:DegradedBelowMegabytes", "2" },
                    { "HealthChecks:DiskSpace:TestHealthy:UnhealthyBelowMegabytes", "1" },
                    { "HealthChecks:DiskSpace:TestHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDiskSpace_UseConfiguration_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDiskSpace("TestUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:DiskSpace:TestUnhealthy:Path", Root },
                    { "HealthChecks:DiskSpace:TestUnhealthy:UnhealthyBelowMegabytes", $"{Unreachable}" },
                    { "HealthChecks:DiskSpace:TestUnhealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            clearJToken: MeasuredValues.Clear,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDiskSpace_UseConfiguration_PathEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDiskSpace("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:DiskSpace:TestNoValues:Path", "" },
                    { "HealthChecks:DiskSpace:TestNoValues:UnhealthyBelowMegabytes", "1" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDiskSpace_UseConfiguration_NoThreshold_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDiskSpace("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?> { { "HealthChecks:DiskSpace:TestNoValues:Path", Root } };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    private static string GetMissingPath()
    {
        if (!OperatingSystem.IsWindows())
        {
            return $"/{Guid.NewGuid():N}";
        }

        var used = DriveInfo.GetDrives().Select(drive => char.ToUpperInvariant(drive.Name[0])).ToHashSet();
        return $"{Enumerable.Range('D', 23).Select(letter => (char)letter).First(letter => !used.Contains(letter))}:\\";
    }
}
