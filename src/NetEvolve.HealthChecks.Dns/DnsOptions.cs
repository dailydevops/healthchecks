namespace NetEvolve.HealthChecks.Dns;

using System.Collections.Generic;

/// <summary>
/// Options for <see cref="DnsHealthCheck"/>.
/// </summary>
public sealed record DnsOptions
{
    /// <summary>
    /// Gets or sets the host name to resolve. It is required.
    /// </summary>
    public string? HostName { get; set; }

    /// <summary>
    /// Gets the addresses that the host name must resolve to. The host name may resolve to more addresses.
    /// </summary>
    /// <remarks>If the list is empty, any address is accepted.</remarks>
    public IList<string> ExpectedAddresses { get; } = [];

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the health check. Default is 1000 ms.
    /// </summary>
    public int Timeout { get; set; } = 1000;
}
