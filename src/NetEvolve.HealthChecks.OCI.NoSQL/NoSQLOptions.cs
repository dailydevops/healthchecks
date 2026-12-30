namespace NetEvolve.HealthChecks.OCI.NoSQL;

/// <summary>
/// Represents configuration options for the NoSQL health check.
/// </summary>
public sealed record NoSQLOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>NosqlClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>NosqlClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>NosqlClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the name or the OCID of the table.
    /// </summary>
    public string? TableNameOrId { get; set; }

    /// <summary>
    /// Gets or sets the OCID of the compartment that contains the table. It is often needed if <see cref="TableNameOrId"/> is a name.
    /// </summary>
    public string? CompartmentId { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
