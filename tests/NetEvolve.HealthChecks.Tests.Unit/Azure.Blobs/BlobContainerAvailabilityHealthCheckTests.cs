namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Blobs;

using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using global::Azure.Storage.Blobs;
using global::Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Blobs;

[TestGroup($"{nameof(Azure)}.{nameof(Blobs)}")]
public sealed class BlobContainerAvailabilityHealthCheckTests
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
        var resource = new FakeBlobContainerClient(statusCode);
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<BlobServiceClient>(new FakeBlobServiceClient(resource));
        _ = services
            .AddHealthChecks()
            .AddBlobContainerAvailability("test", options =>
            {
                options.ContainerName = "test";
                options.Mode = BlobClientCreationMode.ServiceProvider;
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
    private sealed class FakeBlobServiceClient(FakeBlobContainerClient resource) : BlobServiceClient
    {
        public override BlobContainerClient GetBlobContainerClient(string blobContainerName) => resource;
    }

    private sealed class FakeBlobContainerClient(int statusCode) : BlobContainerClient
    {
        public int Requests { get; private set; }

        public override Task<Response<BlobContainerProperties>> GetPropertiesAsync(
            BlobRequestConditions conditions = null!,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests++;

            return statusCode == 200
                ? Task.FromResult(Response.FromValue<BlobContainerProperties>(null!, null!))
                : Task.FromException<Response<BlobContainerProperties>>(
                    new RequestFailedException(statusCode, "Simulated failure.")
                );
        }
    }
}
