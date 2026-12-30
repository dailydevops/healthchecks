namespace NetEvolve.HealthChecks.Oracle.Devart;

/// <summary>
/// Options for <see cref="OracleDevartHealthCheck"/>
/// </summary>
public sealed record OracleDevartOptions
{
    /// <summary>
    /// Gets or sets the connection string for the Oracle database to check.
    /// </summary>
    /// <value>
    /// The connection string used to establish a connection to the Oracle database.
    /// </value>
    public string ConnectionString { get; set; } = default!;

    /// <summary>
    /// Gets or sets the time in milliseconds, including the connect, after which a successful response of the Oracle database is reported as degraded.
    /// </summary>
    /// <value>
    /// The timeout in milliseconds. Default value is 100 milliseconds.
    /// </value>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets the SQL command to execute against the Oracle database.
    /// </summary>
    /// <value>
    /// The SQL command to execute. Default value is defined by <see cref="OracleDevartHealthCheck.DefaultCommand"/>.
    /// </value>
    /// <remarks>
    /// This property is for internal use only.
    /// </remarks>
    public string Command { get; internal set; } = OracleDevartHealthCheck.DefaultCommand;
}
