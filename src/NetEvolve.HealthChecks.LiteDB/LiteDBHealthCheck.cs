namespace NetEvolve.HealthChecks.LiteDB;

using System.IO;
using System.Threading;
using System.Threading.Tasks;
using global::LiteDB;
using global::LiteDB.Engine;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(LiteDBOptions))]
internal sealed partial class LiteDBHealthCheck
{
    private static async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        LiteDBOptions options,
#pragma warning disable S1172 // Unused method parameters should be removed
        CancellationToken cancellationToken
#pragma warning restore S1172 // Unused method parameters should be removed
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (isTimelyResponse, collectionExists) = await Task.Run(() => CollectionExists(options), cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!collectionExists)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"Collection '{options.CollectionName}' does not exist in the database."
            );
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private static bool CollectionExists(LiteDBOptions options)
    {
        var connection = new ConnectionString(options.ConnectionString);
        var isShared = connection.Connection == ConnectionType.Shared;

        // Even a read-only engine deletes an empty log file and the temporary file when it is closed. Outside of
        // Windows this succeeds while the application is using these files, so the engine only gets streams for them.
        // Shared engines exclude each other with a mutex and open the log file inside of it.
        using var log = isShared ? null : OpenLogFile(connection.Filename);
        using var temp = new MemoryStream();
        var settings = new EngineSettings
        {
            Filename = connection.Filename,
            Password = connection.Password,
            Collation = connection.Collation,
            ReadOnly = true,
            LogStream = log,
            TempStream = temp,
        };
        using ILiteEngine engine = isShared ? new SharedEngine(settings) : new LiteEngine(settings);
        using var db = new LiteDatabase(engine, disposeOnClose: false);

        return db.CollectionExists(options.CollectionName);
    }

    private static Stream OpenLogFile(string filename)
    {
        // LiteDB does not expose the name of the log file, which is `<name>-log<extension>`.
        var path = Path.Combine(
            Path.GetDirectoryName(filename) ?? string.Empty,
            $"{Path.GetFileNameWithoutExtension(filename)}-log{Path.GetExtension(filename)}"
        );

        return File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
            : new MemoryStream();
    }
}
