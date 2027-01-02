namespace NetEvolve.HealthChecks.SystemResources;

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(DiskSpaceOptions), true)]
internal sealed partial class DiskSpaceHealthCheck
{
    private const long BytesPerMegabyte = 1024 * 1024;

    private static ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        DiskSpaceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var startTime = Stopwatch.GetTimestamp();

        long freeMegabytes;
        try
        {
            // The space that the user of the process can use, which can be less than the free space of the drive.
            freeMegabytes = new DriveInfo(options.Path!).AvailableFreeSpace / BytesPerMegabyte;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            // The message of the exception depends on the operating system and on its language.
            return ValueTask.FromResult(HealthCheckUnhealthy(failureStatus, name, "The free space cannot be read."));
        }

        var isTimelyResponse =
            options.Timeout == Timeout.Infinite
            || Stopwatch.GetElapsedTime(startTime).TotalMilliseconds <= options.Timeout;

        return ValueTask.FromResult(Evaluate(name, failureStatus, freeMegabytes, options, isTimelyResponse));
    }

    internal static HealthCheckResult Evaluate(
        string name,
        HealthStatus failureStatus,
        long freeMegabytes,
        DiskSpaceOptions options,
        bool isTimelyResponse = true
    )
    {
        if (options.UnhealthyBelowMegabytes > 0 && freeMegabytes < options.UnhealthyBelowMegabytes)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"Only {freeMegabytes} MB are free, the minimum is {options.UnhealthyBelowMegabytes} MB."
            );
        }

        if (options.DegradedBelowMegabytes > 0 && freeMegabytes < options.DegradedBelowMegabytes)
        {
            return HealthCheckResult.Degraded(
                $"{name}: Only {freeMegabytes} MB are free, the minimum is {options.DegradedBelowMegabytes} MB."
            );
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
