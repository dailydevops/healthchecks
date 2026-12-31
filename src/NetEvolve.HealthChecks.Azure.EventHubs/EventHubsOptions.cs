namespace NetEvolve.HealthChecks.Azure.EventHubs;

/// <summary>
/// Represents configuration options for Azure Event Hubs health checks.
/// </summary>
public sealed record EventHubsOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>EventHubProducerClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// Only used in the mode <c>ServiceProvider</c>.
    /// When specified, the health check will resolve the <c>EventHubProducerClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>EventHubProducerClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the client creation mode. This value is required.
    /// </summary>
    public ClientCreationMode? Mode { get; set; }

    /// <summary>
    /// Gets or sets the Azure Event Hubs connection string.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Gets or sets the fully qualified namespace for the Azure Event Hubs resource.
    /// </summary>
    public string? FullyQualifiedNamespace { get; set; }

    /// <summary>
    /// Gets or sets the name of the Event Hub to check.
    /// </summary>
    /// <remarks>
    /// When <see cref="Mode"/> is <see cref="ClientCreationMode.ServiceProvider"/>, the name must match the Event Hub of the registered <c>EventHubProducerClient</c>, ignoring case.
    /// </remarks>
    public string? EventHubName { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds to use when connecting and executing tasks against Event Hubs. Default is 100 milliseconds.
    /// </summary>
    public int Timeout { get; set; } = 100;
}
