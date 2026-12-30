namespace NetEvolve.HealthChecks.ClickHouse;

using global::ClickHouse.Client.ADO;
using SourceGenerator.Attributes;

[GenerateSqlHealthCheck(typeof(ClickHouseConnection), typeof(ClickHouseOptions), true)]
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
