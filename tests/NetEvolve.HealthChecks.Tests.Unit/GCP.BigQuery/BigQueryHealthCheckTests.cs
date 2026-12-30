namespace NetEvolve.HealthChecks.Tests.Unit.GCP.BigQuery;

using System;
using System.Threading;
using System.Threading.Tasks;
using Google.Api.Gax;
using Google.Apis.Bigquery.v2.Data;
using Google.Cloud.BigQuery.V2;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.BigQuery;
using TUnit.Mocks;

[TestGroup($"GCP.{nameof(BigQuery)}")]
public sealed class BigQueryHealthCheckTests
{
    private const string TestName = $"GCP.{nameof(BigQuery)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<BigQueryOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new BigQueryHealthCheck(serviceProvider, optionsMonitor);

        // Act
        async Task Act() => _ = await check.CheckHealthAsync(null!, default);

        // Assert
        _ = await Assert.ThrowsAsync<ArgumentNullException>("context", Act);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCancellationTokenIsCancelled_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<BigQueryOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new BigQueryHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };
        var cancelledToken = new CancellationToken(true);

        // Act
        var result = await check.CheckHealthAsync(context, cancelledToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Cancellation requested.");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenOptionsAreNull_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<BigQueryOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new BigQueryHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var result = await check.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Missing configuration.");
        }
    }

    [Test]
    [Arguments(0, Timeout.Infinite, HealthStatus.Healthy)]
    [Arguments(1, Timeout.Infinite, HealthStatus.Healthy)]
    [Arguments(0, 0, HealthStatus.Degraded)]
    public async Task CheckHealthAsync_WhenResponseContainsItems_ShouldReturnExpectedStatus(
        int count,
        int timeout,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new StaticBigQueryClient(count);
        var services = new ServiceCollection();
        _ = services.AddSingleton<BigQueryClient>(client);
        _ = services.Configure<BigQueryOptions>(TestName, options =>
        {
            options.Timeout = timeout;
        });
        await using var serviceProvider = services.BuildServiceProvider();
        var check = new BigQueryHealthCheck(
            serviceProvider,
            serviceProvider.GetRequiredService<IOptionsMonitor<BigQueryOptions>>()
        );
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var result = await check.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(expected);
            _ = await Assert.That(result.Exception).IsNull();
        }
    }

    private sealed class StaticBigQueryClient(int count) : BigQueryClient
    {
        public override PagedAsyncEnumerable<DatasetList, BigQueryDataset> ListDatasetsAsync(
            ListDatasetsOptions options = null!
        ) => new StaticPages(count);
    }

    private sealed class StaticPages(int count) : PagedAsyncEnumerable<DatasetList, BigQueryDataset>
    {
        public override Task<Page<BigQueryDataset>> ReadPageAsync(
            int pageSize,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(new Page<BigQueryDataset>(new BigQueryDataset[count], string.Empty));
        }
    }
}
