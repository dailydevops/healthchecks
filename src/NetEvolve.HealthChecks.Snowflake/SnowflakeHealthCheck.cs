namespace NetEvolve.HealthChecks.Snowflake;

using global::Snowflake.Data.Client;
using SourceGenerator.Attributes;

[GenerateSqlHealthCheck(typeof(SnowflakeDbConnection), typeof(SnowflakeOptions), true)]
internal sealed partial class SnowflakeHealthCheck
{
    /// <summary>
    /// The default sql command.
    /// </summary>
    // `SELECT 1;` would do as well. The emulator of the integration tests reports integer columns with a type name
    // that the driver does not know, so the default uses a boolean and the tests cover the default.
    public const string DefaultCommand = "SELECT TRUE;";
}
