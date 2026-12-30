namespace NetEvolve.HealthChecks.Tests.Unit.CouchDb;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.CouchDb;

[TestGroup(nameof(CouchDb))]
public sealed class CouchDbMissingDatabaseNameTests
{
    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenDatabaseNameIsMissing_ReportsValidationError(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddCouchDb("Test", options =>
            {
                options.ConnectionString = "http://127.0.0.1:1";
                options.Timeout = 5_000;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Entries["Test"].Exception).IsNotNull().And.IsTypeOf<OptionsValidationException>();
    }
}
