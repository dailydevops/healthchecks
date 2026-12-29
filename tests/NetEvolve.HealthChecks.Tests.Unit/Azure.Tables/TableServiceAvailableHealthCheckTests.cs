namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Tables;

using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using global::Azure.Data.Tables;
using global::Azure.Data.Tables.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Tables;

[TestGroup($"{nameof(Azure)}.{nameof(Tables)}")]
public sealed class TableServiceAvailableHealthCheckTests
{
    [Test]
    public async Task CheckHealthAsync_WhenAccountHasNoTables_ShouldBeHealthyAndRequestOneEntry(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var client = new EmptyTableServiceClient();
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<TableServiceClient>(client);
        _ = services
            .AddHealthChecks()
            .AddTableServiceAvailability("test", options =>
            {
                options.Mode = TableClientCreationMode.ServiceProvider;
                options.Timeout = Timeout.Infinite;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(client.RequestedPageSize).IsEqualTo(1);
        }
    }

    private sealed class EmptyTableServiceClient : TableServiceClient
    {
        public int? RequestedPageSize { get; private set; }

        public override AsyncPageable<TableItem> QueryAsync(
            string? filter = null,
            int? maxPerPage = null,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestedPageSize = maxPerPage;

            return AsyncPageable<TableItem>.FromPages([Page<TableItem>.FromValues([], null, null!)]);
        }
    }
}
