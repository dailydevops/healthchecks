namespace NetEvolve.HealthChecks.GCP.ArtifactRegistry;

/// <summary>
/// Represents configuration options for the Artifact Registry health check.
/// </summary>
public sealed record ArtifactRegistryOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>ArtifactRegistryClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>ArtifactRegistryClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>ArtifactRegistryClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the ID of the project that contains the repository.
    /// </summary>
    public string? ProjectId { get; set; }

    /// <summary>
    /// Gets or sets the location of the repository, for example <c>europe-west3</c>.
    /// </summary>
    public string? Location { get; set; }

    /// <summary>
    /// Gets or sets the ID of the repository.
    /// </summary>
    public string? RepositoryId { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
