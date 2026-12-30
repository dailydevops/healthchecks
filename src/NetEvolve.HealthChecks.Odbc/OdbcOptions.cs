namespace NetEvolve.HealthChecks.Odbc;

/// <summary>
/// Options for <see cref="OdbcHealthCheck"/>
/// </summary>
public sealed record OdbcOptions
{
    /// <summary>
    /// Gets or sets the connection string for the ODBC database to check.
    /// </summary>
    /// <value>
    /// The connection string used to establish a connection to the ODBC database.
    /// </value>
    public string ConnectionString { get; set; } = default!;

    /// <summary>
    /// Gets or sets the time in milliseconds, including the connect, after which a successful response of the ODBC database is reported as degraded.
    /// </summary>
    /// <value>
    /// The timeout in milliseconds. Default value is 100 milliseconds.
    /// </value>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets or sets the SQL command to execute against the ODBC database.
    /// </summary>
    /// <value>
    /// The SQL command to execute. Default value is <c>SELECT 1;</c>.
    /// </value>
    /// <remarks>
    /// Databases that require a <c>FROM</c> clause need their own command, for example
    /// <c>SELECT 1 FROM RDB$DATABASE</c> for Firebird. The command is executed as is and must not be built from
    /// untrusted input.
    /// </remarks>
    public string Command { get; set; } = OdbcHealthCheck.DefaultCommand;
}
