namespace NetEvolve.HealthChecks.OCI.ObjectStorage;

/// <summary>
/// Represents configuration options for the ObjectStorage health check.
/// </summary>
public sealed record ObjectStorageOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>ObjectStorageClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>ObjectStorageClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>ObjectStorageClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the Object Storage namespace of the tenancy.
    /// </summary>
    public string? NamespaceName { get; set; }

    /// <summary>
    /// Gets or sets the name of the bucket.
    /// </summary>
    public string? BucketName { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
