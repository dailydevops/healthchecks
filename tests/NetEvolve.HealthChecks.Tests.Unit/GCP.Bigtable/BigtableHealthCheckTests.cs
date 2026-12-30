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
        var client = new StaticBigtableTableAdminClient(count);
        var services = new ServiceCollection();
        _ = services.AddSingleton<BigtableTableAdminClient>(client);
        _ = services.Configure<BigtableOptions>(TestName, options =>
        {
            options.Timeout = timeout;
            options.ProjectName = "test-project";
            options.InstanceId = "test-instance";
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
            _ = await Assert.That(result.Status).IsEqualTo(expected);
            _ = await Assert.That(result.Exception).IsNull();
            _ = await Assert.That(client.Parent).IsEqualTo("projects/test-project/instances/test-instance");
        }
    }

    private sealed class StaticBigtableTableAdminClient(int count) : BigtableTableAdminClient
    {
        public string? Parent { get; private set; }

        // The overloads for string and InstanceName both end up here.
        public override PagedAsyncEnumerable<ListTablesResponse, Table> ListTablesAsync(
            ListTablesRequest request,
            CallSettings callSettings = null!
        )
        {
            Parent = request.Parent;

            return new StaticPages(count);
        }
    }

    private sealed class StaticPages(int count) : PagedAsyncEnumerable<ListTablesResponse, Table>
    {
        public override Task<Page<Table>> ReadPageAsync(int pageSize, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(new Page<Table>(new Table[count], string.Empty));
        }
    }
}
