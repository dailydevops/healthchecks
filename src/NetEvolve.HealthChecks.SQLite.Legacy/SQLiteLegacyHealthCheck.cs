namespace NetEvolve.HealthChecks.SQLite.Legacy;

using System.Data.SQLite;
using SourceGenerator.Attributes;

[GenerateSqlHealthCheck(typeof(SQLiteConnection), typeof(SQLiteLegacyOptions), true)]
internal sealed partial class SQLiteLegacyHealthCheck
{
    /// <summary>
    /// The default sql command.
    /// </summary>
    public const string DefaultCommand = "SELECT 1;";

    // By default a missing database file is created, a probe must report it instead.
    static partial void PrepareConnectionString(ref string connectionString)
    {
        // SQLite rejects an explicit URI mode that exceeds the mode of the connection.
        if (!connectionString.Contains("mode=rwc", StringComparison.OrdinalIgnoreCase))
        {
            connectionString = new SQLiteConnectionStringBuilder(connectionString)
            {
                FailIfMissing = true,
            }.ConnectionString;
        }
    }
}
