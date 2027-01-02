namespace NetEvolve.HealthChecks.SystemResources;

/// <summary>
/// Options for <see cref="ProcessMemoryHealthCheck"/>.
/// </summary>
public sealed record ProcessMemoryOptions
{
    /// <summary>
    /// Gets or sets the memory in megabytes above which the health check reports <c>Degraded</c>.
    /// Default is 0, which disables this threshold.
    /// </summary>
    public long DegradedAboveMegabytes { get; set; }

    /// <summary>
    /// Gets or sets the memory in megabytes above which the health check reports <c>Unhealthy</c>.
    /// Default is 0, which disables this threshold.
    /// </summary>
    public long UnhealthyAboveMegabytes { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the health check. Default is 1000 ms.
    /// </summary>
    public int Timeout { get; set; } = 1000;
}
