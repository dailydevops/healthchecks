namespace NetEvolve.HealthChecks.Tests.Unit.LiteDB;

using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using global::LiteDB;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.LiteDB;

[TestGroup(nameof(LiteDB))]
public sealed class LiteDBFileAccessTests
{
    private const string CollectionName = "orders";

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenDatabaseFileIsMissing_DoesNotCreateIt(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var directory = Directory.CreateTempSubdirectory("litedb_access_");
        try
        {
            // Act
            var report = await CheckHealthAsync(
                $"Filename={Path.Combine(directory.FullName, "missing.db")}",
                cancellationToken
            );

            // Assert
            using (Assert.Multiple())
            {
                _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Unhealthy);
                _ = await Assert.That(directory.GetFiles()).IsEmpty();
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>
    /// The application keeps its engine open. Windows reports a second writer as sharing violation, other systems do not.
    /// There, the probe could change or delete the files behind the back of the application.
    /// </summary>
    [Test]
    [Arguments(false, "")]
    [Arguments(true, "")]
    [Arguments(false, ";Password=unit-test")]
    [Arguments(true, ";Password=unit-test")]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenApplicationHoldsDatabase_IsHealthyAndDoesNotChangeFiles(
        bool isLogEmpty,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var directory = Directory.CreateTempSubdirectory("litedb_access_");
        try
        {
            var connectionString = $"Filename={Path.Combine(directory.FullName, "application.db")}{password}";
            using var application = new LiteDatabase(connectionString);
            _ = application.GetCollection(CollectionName).Insert(new BsonDocument { ["_id"] = 1 });
            if (isLogEmpty)
            {
                application.Checkpoint();
            }

            var before = ReadFiles(directory);

            // Act
            var report = await CheckHealthAsync(connectionString, cancellationToken);

            // Assert
            using (Assert.Multiple())
            {
                _ = await Assert.That(before.Length).IsEqualTo(2);
                _ = await Assert.That(report.Entries.All(e => e.Value.Status == HealthStatus.Healthy)).IsTrue();
                _ = await Assert.That(ReadFiles(directory)).IsEquivalentTo(before);
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenConnectionIsShared_IsHealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var directory = Directory.CreateTempSubdirectory("litedb_access_");
        try
        {
            var connectionString = $"Filename={Path.Combine(directory.FullName, "application.db")};Connection=shared";
            using var application = new LiteDatabase(connectionString);
            _ = application.GetCollection(CollectionName).Insert(new BsonDocument { ["_id"] = 1 });

            // Act
            var report = await CheckHealthAsync(connectionString, cancellationToken);

            // Assert
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static string[] ReadFiles(DirectoryInfo directory) =>
        [
            .. directory
                .GetFiles()
                .OrderBy(file => file.Name, StringComparer.Ordinal)
                .Select(file =>
                {
                    using var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var content = new MemoryStream();
                    stream.CopyTo(content);
                    return $"{file.Name}: {Convert.ToBase64String(content.ToArray())}";
                }),
        ];

    /// <summary>
    /// Registers several checks for the same file, which the service runs at the same time.
    /// </summary>
    private static async Task<HealthReport> CheckHealthAsync(
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        var builder = services.AddHealthChecks();
        for (var i = 0; i < 4; i++)
        {
            _ = builder.AddLiteDB($"Test{i}", options =>
            {
                options.ConnectionString = connectionString;
                options.CollectionName = CollectionName;
                options.Timeout = 10_000;
            });
        }

        await using var provider = services.BuildServiceProvider();

        return await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);
    }
}
