namespace NetEvolve.HealthChecks.Tests.Unit.GCP.PubSub;

using System;
using System.Threading;
using System.Threading.Tasks;
using Google.Api.Gax;
using Google.Api.Gax.Grpc;
using Google.Api.Gax.ResourceNames;
using Google.Cloud.PubSub.V1;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.PubSub;
using TUnit.Mocks;

[TestGroup($"GCP.{nameof(PubSub)}")]
public sealed class PubSubHealthCheckTests
{
    private const string TestName = $"GCP.{nameof(PubSub)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<PubSubOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new PubSubHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<PubSubOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new PubSubHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<PubSubOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new PubSubHealthCheck(serviceProvider, optionsMonitor);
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
        var services = new ServiceCollection();
        _ = services.AddSingleton<PublisherServiceApiClient>(new StaticPublisherServiceApiClient(count));
        _ = services.Configure<PubSubOptions>(TestName, options =>
        {
            options.Timeout = timeout;
            options.ProjectName = "test";
        });
        await using var serviceProvider = services.BuildServiceProvider();
        var check = new PubSubHealthCheck(
            serviceProvider,
            serviceProvider.GetRequiredService<IOptionsMonitor<PubSubOptions>>()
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

    private sealed class StaticPublisherServiceApiClient(int count) : PublisherServiceApiClient
    {
        public override PagedAsyncEnumerable<ListTopicsResponse, Topic> ListTopicsAsync(
            ProjectName project,
            string pageToken = null!,
            int? pageSize = null,
            CallSettings callSettings = null!
        ) => new StaticPages(count);
    }

    private sealed class StaticPages(int count) : PagedAsyncEnumerable<ListTopicsResponse, Topic>
    {
        public override Task<Page<Topic>> ReadPageAsync(int pageSize, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(new Page<Topic>(new Topic[count], string.Empty));
        }
    }
}
