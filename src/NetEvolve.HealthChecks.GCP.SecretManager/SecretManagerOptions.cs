namespace NetEvolve.HealthChecks.GCP.SecretManager;

/// <summary>
/// Represents configuration options for the SecretManager health check.
/// </summary>
public sealed record SecretManagerOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>SecretManagerServiceClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>SecretManagerServiceClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>SecretManagerServiceClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the ID of the project that contains the secret.
    /// </summary>
    public string? ProjectId { get; set; }

    /// <summary>
    /// Gets or sets the ID of the secret.
    /// </summary>
    public string? SecretId { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
