namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System.Threading;
using Microsoft.Data.Sqlite;

internal sealed class SlowOpenConnection(string? connectionString) : SqliteConnection(connectionString)
{
    public override void Open()
    {
        Thread.Sleep(200);
        base.Open();
    }
}
