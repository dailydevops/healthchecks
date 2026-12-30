namespace NetEvolve.HealthChecks.GCP.Spanner;

/// <summary>
/// Options for <see cref="SpannerHealthCheck"/>
/// </summary>
public sealed record SpannerOptions
{
    /// <summary>
    /// Gets or sets the connection string for the Spanner database to check.
    /// </summary>
    /// <value>
    /// The connection string used to establish a connection to the Spanner database.
    /// </value>
    public string ConnectionString { get; set; } = default!;

    /// <summary>
    /// Gets or sets the timeout in milliseconds to use when connecting and executing tasks against the Spanner database.
    /// </summary>
    /// <value>
    /// The timeout in milliseconds. Default value is 100 milliseconds.
    /// </value>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets the SQL command to execute against the Spanner database.
    /// </summary>
    /// <value>
    /// The SQL command to execute. Default value is defined by <see cref="SpannerHealthCheck.DefaultCommand"/>.
    /// </value>
    /// <remarks>
    /// This property is for internal use only.
    /// </remarks>
    public string Command { get; internal set; } = SpannerHealthCheck.DefaultCommand;
}
