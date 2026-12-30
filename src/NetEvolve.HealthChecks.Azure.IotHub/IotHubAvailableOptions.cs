namespace NetEvolve.HealthChecks.Azure.IotHub;

/// <summary>
/// Options for the <see cref="IotHubAvailableHealthCheck"/>.
/// </summary>
public sealed record IotHubAvailableOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>ServiceClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>ServiceClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>ServiceClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the mode to create the client.
    /// </summary>
    public ClientCreationMode? Mode { get; set; }

    /// <summary>
    /// Gets or sets the host name of the hub, for example <c>my-hub.azure-devices.net</c>.
    /// </summary>
    public string? HostName { get; set; }

    /// <summary>
    /// Gets or sets the connection string.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    public int Timeout { get; set; } = 100;
}
