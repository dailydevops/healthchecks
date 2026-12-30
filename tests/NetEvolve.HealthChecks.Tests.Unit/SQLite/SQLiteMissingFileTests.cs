namespace NetEvolve.HealthChecks.Tests.Unit.SQLite;

using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SQLite;
using NetEvolve.HealthChecks.SQLite.Legacy;

[TestGroup(nameof(SQLite))]
public sealed class SQLiteMissingFileTests
{
    [Test]
    public async Task AddSQLite_WhenDatabaseFileIsMissing_ShouldReturnUnhealthyAndCreateNoFile(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await VerifyMissingFileAsync((builder, path) => builder.AddSQLite("Test", options =>
                {
                    options.ConnectionString = $"Data Source={path};Pooling=False";
                    options.Timeout = Timeout.Infinite;
                }), cancellationToken);
    }

    [Test]
    public async Task AddSQLiteLegacy_WhenDatabaseFileIsMissing_ShouldReturnUnhealthyAndCreateNoFile(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await VerifyMissingFileAsync((builder, path) => builder.AddSQLiteLegacy("Test", options =>
                {
                    options.ConnectionString = $"Data Source={path};Pooling=False";
                    options.Timeout = Timeout.Infinite;
                }), cancellationToken);
    }

    [Test]
    [Arguments("Data Source={0};Pooling=False")]
    [Arguments("Data Source={0};Pooling=False;Mode=ReadOnly")]
    [Arguments("Data Source=file:{0}?mode=rwc;Pooling=False")]
    public async Task AddSQLite_WhenDatabaseFileExists_ShouldReturnHealthy(
        string format,
        CancellationToken cancellationToken = default
    ) => await VerifyExistingFileAsync((builder, path) => builder.AddSQLite("Test", options =>
                {
                    options.ConnectionString = string.Format(CultureInfo.InvariantCulture, format, path);
                    options.Timeout = Timeout.Infinite;
                }), cancellationToken);

    [Test]
    [Arguments("Data Source={0};Pooling=False")]
    [Arguments("FullUri=file:{0}?mode=rwc;Pooling=False")]
    public async Task AddSQLiteLegacy_WhenDatabaseFileExists_ShouldReturnHealthy(
        string format,
        CancellationToken cancellationToken = default
    ) => await VerifyExistingFileAsync((builder, path) => builder.AddSQLiteLegacy("Test", options =>
                {
                    options.ConnectionString = string.Format(CultureInfo.InvariantCulture, format, path);
                    options.Timeout = Timeout.Infinite;
                }), cancellationToken);

    private static async Task VerifyExistingFileAsync(
        Func<IHealthChecksBuilder, string, IHealthChecksBuilder> register,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var directory = Directory.CreateTempSubdirectory("healthchecks-");
        try
        {
            // Arrange, an empty file is a valid empty database
            var path = Path.Combine(directory.FullName, "existing.db").Replace('\\', '/');
            await File.WriteAllBytesAsync(path, [], cancellationToken);
            var services = new ServiceCollection();
            _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
            _ = register(services.AddHealthChecks(), path);
            await using var provider = services.BuildServiceProvider();

            // Act
            var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

            // Assert
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static async Task VerifyMissingFileAsync(
        Func<IHealthChecksBuilder, string, IHealthChecksBuilder> register,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var directory = Directory.CreateTempSubdirectory("healthchecks-");
        try
        {
            // Arrange
            var path = Path.Combine(directory.FullName, "missing.db");
            var services = new ServiceCollection();
            _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
            _ = register(services.AddHealthChecks(), path);
            await using var provider = services.BuildServiceProvider();

            // Act
            var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

            // Assert
            using (Assert.Multiple())
            {
                _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Unhealthy);
                _ = await Assert.That(File.Exists(path)).IsFalse();
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
