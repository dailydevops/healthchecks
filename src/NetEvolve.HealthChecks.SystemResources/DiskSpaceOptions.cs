namespace NetEvolve.HealthChecks.SystemResources;

/// <summary>
/// Options for <see cref="DiskSpaceHealthCheck"/>.
/// </summary>
public sealed record DiskSpaceOptions
{
    /// <summary>
    /// Gets or sets a fully qualified path on the drive that is checked. It is required.
    /// </summary>
    /// <remarks>On Windows, the drive of the path is checked. Network paths are not supported.</remarks>
    public string? Path { get; set; }

    /// <summary>
    /// Gets or sets the free space in megabytes below which the health check reports <c>Degraded</c>.
    /// Default is 0, which disables this threshold.
    /// </summary>
    public long DegradedBelowMegabytes { get; set; }

    /// <summary>
    /// Gets or sets the free space in megabytes below which the health check reports <c>Unhealthy</c>.
    /// Default is 0, which disables this threshold.
    /// </summary>
    public long UnhealthyBelowMegabytes { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the health check. Default is 1000 ms.
    /// </summary>
    public int Timeout { get; set; } = 1000;
}
