namespace NetEvolve.HealthChecks.DuckDB;

using global::DuckDB.NET.Data;
using SourceGenerator.Attributes;

[GenerateSqlHealthCheck(typeof(DuckDBConnection), typeof(DuckDBOptions), true)]
internal sealed partial class DuckDBHealthCheck
{
    /// <summary>
    /// The default sql command.
    /// </summary>
    public const string DefaultCommand = "SELECT 1;";

    // DuckDB creates a missing database file, a probe must report it instead.
    static partial void PrepareConnectionString(ref string connectionString)
    {
        var dataSource = new DuckDBConnectionStringBuilder { ConnectionString = connectionString }.DataSource;

        // Only plain paths are checked. DuckDB resolves "~" itself, and a prefix such as ":memory:", "md:" or "s3:"
        // is no local file. A colon at index 1 belongs to a Windows drive.
        if (
            !dataSource.StartsWith('~')
            && dataSource.IndexOf(':', StringComparison.Ordinal) is -1 or 1
            && !File.Exists(dataSource)
        )
        {
            throw new FileNotFoundException("The database file does not exist.", dataSource);
        }
    }
}
