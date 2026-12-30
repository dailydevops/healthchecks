namespace NetEvolve.HealthChecks.Tests.Unit.GCP.Bigtable;

using System;
using System.Threading;
using System.Threading.Tasks;
using Google.Api.Gax;
using Google.Api.Gax.Grpc;
using Google.Cloud.Bigtable.Admin.V2;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.Bigtable;
using TUnit.Mocks;

[TestGroup($"GCP.{nameof(Bigtable)}")]
public sealed class BigtableHealthCheckTests
{
    private const string TestName = $"GCP.{nameof(Bigtable)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<BigtableOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new BigtableHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<BigtableOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new BigtableHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<BigtableOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new BigtableHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WhenResponseIsEmpty_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var services = new ServiceCollection();
        _ = services.AddSingleton<BigtableTableAdminClient>(new EmptyBigtableTableAdminClient());
        _ = services.Configure<BigtableOptions>(TestName, options =>
        {
            options.Timeout = Timeout.Infinite;
            options.ProjectName = "projects/test/instances/test";
        });
        await using var serviceProvider = services.BuildServiceProvider();
        var check = new BigtableHealthCheck(
            serviceProvider,
            serviceProvider.GetRequiredService<IOptionsMonitor<BigtableOptions>>()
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
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Exception).IsNull();
        }
    }

    private sealed class EmptyBigtableTableAdminClient : BigtableTableAdminClient
    {
        public override PagedAsyncEnumerable<ListTablesResponse, Table> ListTablesAsync(
            string parent,
            string pageToken = null!,
            int? pageSize = null,
            CallSettings callSettings = null!
        ) => new EmptyPages();
    }

    private sealed class EmptyPages : PagedAsyncEnumerable<ListTablesResponse, Table>
    {
        public override Task<Page<Table>> ReadPageAsync(int pageSize, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(new Page<Table>([], string.Empty));
        }
    }
}
