namespace NetEvolve.HealthChecks.Azure.AppConfiguration;

/// <summary>
/// Represents configuration options for the AppConfiguration health check.
/// </summary>
public sealed record AppConfigurationOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>ConfigurationClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>ConfigurationClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>ConfigurationClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the key of the configuration setting.
    /// </summary>
    public string? Key { get; set; }

    /// <summary>
    /// Gets or sets the label of the configuration setting. By default, the setting without a label is requested.
    /// </summary>
    public string? Label { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
