namespace NetEvolve.HealthChecks.Tests.Integration.Odbc;

using System;
using System.Data.Odbc;
using System.Threading;
using System.Threading.Tasks;
using CliWrap;
using CliWrap.Buffered;
using Microsoft.Data.SqlClient;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Tests.Integration.SqlServer;

[ClassDataSource<SqlServerDatabase>(Shared = SharedType.PerClass)]
[InheritsTests]
[TestGroup("Z03TestGroup")]
public class OdbcSqlServerHealthCheckTests : OdbcHealthCheckTestsBase
{
    private readonly SqlServerDatabase _database;
    private string? _connectionString;

    public OdbcSqlServerHealthCheckTests(SqlServerDatabase database) => _database = database;

    // The lock is required, because the tests of all target frameworks run in parallel.
    [Before(Class)]
    public static async Task InstallDriverOnLinux(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        const string script = """
            test -d /opt/microsoft/msodbcsql17 || {
              sudo -n apt-get update -qq &&
              sudo -n ACCEPT_EULA=Y DEBIAN_FRONTEND=noninteractive \
                apt-get install -y -qq -o Acquire::Retries=3 -o DPkg::Lock::Timeout=60 msodbcsql17
            }
            """;
        _ = await Cli.Wrap("flock")
            .WithArguments(["/tmp/msodbcsql17.lock", "sh", "-c", script])
            .ExecuteBufferedAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    protected override string GetConnectionString()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            var sqlBuilder = new SqlConnectionStringBuilder(_database.ConnectionString);
            var odbcBuilder = new OdbcConnectionStringBuilder { Driver = "ODBC Driver 17 for SQL Server" };

            // Map sqlBuilder properties to odbcBuilder
            odbcBuilder["Server"] = sqlBuilder.DataSource;
            odbcBuilder["Database"] = sqlBuilder.InitialCatalog;
            odbcBuilder["UID"] = sqlBuilder.UserID;
            odbcBuilder["PWD"] = sqlBuilder.Password;

            _connectionString = odbcBuilder.ToString();
        }

        return _connectionString;
    }
}
