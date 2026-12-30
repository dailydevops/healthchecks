namespace NetEvolve.HealthChecks.ClickHouse;

using global::ClickHouse.Client.ADO;
using SourceGenerator.Attributes;

// The client queries the version and the time zone of the server to open a connection, a second query proves nothing more.
[GenerateSqlHealthCheck(typeof(ClickHouseConnection), typeof(ClickHouseOptions), true, OpenRunsQuery = true)]
internal sealed partial class ClickHouseHealthCheck
{
    /// <summary>
    /// The default sql command.
    /// </summary>
    public const string DefaultCommand = "SELECT 1;";

    // The client does not release the HTTP handler of a session, and a single query needs none.
    static partial void PrepareConnectionString(ref string connectionString)
    {
        var builder = new ClickHouseConnectionStringBuilder(connectionString);
        if (builder.UseSession)
        {
            builder.UseSession = false;
            connectionString = builder.ConnectionString;
        }
    }
}
