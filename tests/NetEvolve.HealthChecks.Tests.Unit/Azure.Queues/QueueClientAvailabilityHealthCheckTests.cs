namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Queues;

using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using global::Azure.Storage.Queues;
using global::Azure.Storage.Queues.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Queues;

[TestGroup($"{nameof(Azure)}.{nameof(Queues)}")]
public sealed class QueueClientAvailabilityHealthCheckTests
{
    [Test]
    [Arguments(200, HealthStatus.Healthy)]
    [Arguments(404, HealthStatus.Unhealthy)]
    [Arguments(403, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_Always_ShouldOnlyRequestProperties(
        int statusCode,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var resource = new FakeQueueClient(statusCode);
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<QueueServiceClient>(new FakeQueueServiceClient(resource));
        _ = services
            .AddHealthChecks()
            .AddQueueClientAvailability("test", options =>
            {
                options.QueueName = "test";
                options.Mode = QueueClientCreationMode.ServiceProvider;
                options.Timeout = Timeout.Infinite;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(expected);
            _ = await Assert.That(resource.Requests).IsEqualTo(1);
        }
    }

    // Listing and existence calls are not overridden, so they would fail the check.
    private sealed class FakeQueueServiceClient(FakeQueueClient resource) : QueueServiceClient
    {
        public override QueueClient GetQueueClient(string queueName) => resource;
    }

    private sealed class FakeQueueClient(int statusCode) : QueueClient
    {
        public int Requests { get; private set; }

        public override Task<Response<QueueProperties>> GetPropertiesAsync(
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests++;

            return statusCode == 200
                ? Task.FromResult(Response.FromValue<QueueProperties>(null!, null!))
                : Task.FromException<Response<QueueProperties>>(
                    new RequestFailedException(statusCode, "Simulated failure.")
                );
        }
    }
}
