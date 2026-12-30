namespace NetEvolve.HealthChecks.SQLite.Legacy;

/// <summary>
/// Options for <see cref="SQLiteLegacyHealthCheck"/>
/// </summary>
public sealed record SQLiteLegacyOptions
{
    /// <summary>
    /// Gets or sets the connection string for the SQLite database to check.
    /// </summary>
    /// <value>
    /// The connection string used to establish a connection to the SQLite database.
    /// </value>
    public string ConnectionString { get; set; } = default!;

    /// <summary>
    /// Gets or sets the time in milliseconds, including the connect, after which a successful response of the SQLite database is reported as degraded.
    /// </summary>
    /// <value>
    /// The timeout in milliseconds. Default value is 100 milliseconds.
    /// </value>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets the SQL command to execute against the SQLite database.
    /// </summary>
    /// <value>
    /// The SQL command to execute. Default value is defined by <see cref="SQLiteLegacyHealthCheck.DefaultCommand"/>.
    /// </value>
    /// <remarks>
    /// This property is for internal use only.
    /// </remarks>
    public string Command { get; internal set; } = SQLiteLegacyHealthCheck.DefaultCommand;
}
