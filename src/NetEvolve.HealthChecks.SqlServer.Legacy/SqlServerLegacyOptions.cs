namespace NetEvolve.HealthChecks.SqlServer.Legacy;

/// <summary>
/// Options for <see cref="SqlServerLegacyHealthCheck"/>
/// </summary>
public sealed record SqlServerLegacyOptions
{
    /// <summary>
    /// Gets or sets the connection string for the SQL Server database to check.
    /// </summary>
    /// <value>
    /// The connection string used to establish a connection to the SQL Server database.
    /// </value>
    public string ConnectionString { get; set; } = default!;

    /// <summary>
    /// Gets or sets the time in milliseconds, including the connect, after which a successful response of the SQL Server database is reported as degraded.
    /// </summary>
    /// <value>
    /// The timeout in milliseconds. Default value is 100 milliseconds.
    /// </value>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets the SQL command to execute against the SQL Server database.
    /// </summary>
    /// <value>
    /// The SQL command to execute. Default value is defined by <see cref="SqlServerLegacyHealthCheck.DefaultCommand"/>.
    /// </value>
    /// <remarks>
    /// This property is for internal use only.
    /// </remarks>
    public string Command { get; internal set; } = SqlServerLegacyHealthCheck.DefaultCommand;
}
