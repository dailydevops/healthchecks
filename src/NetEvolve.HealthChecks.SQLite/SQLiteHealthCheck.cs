namespace NetEvolve.HealthChecks.SQLite;

using Microsoft.Data.Sqlite;
using SourceGenerator.Attributes;

[GenerateSqlHealthCheck(typeof(SqliteConnection), typeof(SQLiteOptions), true)]
internal sealed partial class SQLiteHealthCheck
{
    /// <summary>
    /// The default sql command.
    /// </summary>
    public const string DefaultCommand = "SELECT 1;";

    // The default mode creates a missing database file, a probe must report it instead.
    static partial void PrepareConnectionString(ref string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (
            builder.Mode == SqliteOpenMode.ReadWriteCreate
            // SQLite rejects an explicit URI mode that exceeds the mode of the connection.
            && !builder.DataSource.Contains("mode=rwc", StringComparison.OrdinalIgnoreCase)
        )
        {
            builder.Mode = SqliteOpenMode.ReadWrite;
            connectionString = builder.ConnectionString;
        }
    }
}
