namespace NetEvolve.HealthChecks.SystemResources;

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ProcessMemoryOptions), true)]
internal sealed partial class ProcessMemoryHealthCheck
{
    private const long BytesPerMegabyte = 1024 * 1024;

    private static ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        ProcessMemoryOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var startTime = Stopwatch.GetTimestamp();

        // The physical memory that is mapped to the process (working set).
        var usedMegabytes = Environment.WorkingSet / BytesPerMegabyte;

        var isTimelyResponse =
            options.Timeout == Timeout.Infinite
            || Stopwatch.GetElapsedTime(startTime).TotalMilliseconds <= options.Timeout;

        return ValueTask.FromResult(Evaluate(name, failureStatus, usedMegabytes, options, isTimelyResponse));
    }

    internal static HealthCheckResult Evaluate(
        string name,
        HealthStatus failureStatus,
        long usedMegabytes,
        ProcessMemoryOptions options,
        bool isTimelyResponse = true
    )
    {
        if (options.UnhealthyAboveMegabytes > 0 && usedMegabytes > options.UnhealthyAboveMegabytes)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"The process uses {usedMegabytes} MB, the maximum is {options.UnhealthyAboveMegabytes} MB."
            );
        }

        if (options.DegradedAboveMegabytes > 0 && usedMegabytes > options.DegradedAboveMegabytes)
        {
            return HealthCheckResult.Degraded(
                $"{name}: The process uses {usedMegabytes} MB, the maximum is {options.DegradedAboveMegabytes} MB."
            );
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
