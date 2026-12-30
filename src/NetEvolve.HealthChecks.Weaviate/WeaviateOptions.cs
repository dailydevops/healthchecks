namespace NetEvolve.HealthChecks.Weaviate;

/// <summary>
/// Represents configuration options for the Weaviate health check.
/// </summary>
public sealed record WeaviateOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>WeaviateClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>WeaviateClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>WeaviateClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
