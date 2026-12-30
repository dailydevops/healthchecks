namespace NetEvolve.HealthChecks.OCI.Notifications;

/// <summary>
/// Represents configuration options for the Notifications health check.
/// </summary>
public sealed record NotificationsOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>NotificationControlPlaneClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>NotificationControlPlaneClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>NotificationControlPlaneClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the OCID of the topic.
    /// </summary>
    public string? TopicId { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
