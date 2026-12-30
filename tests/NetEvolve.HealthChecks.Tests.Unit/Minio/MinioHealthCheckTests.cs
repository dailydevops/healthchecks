namespace NetEvolve.HealthChecks.Tests.Unit.Minio;

using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using global::Minio;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Minio;
using TUnit.Mocks;

[TestGroup(nameof(Minio))]
public class MinioHealthCheckTests
{
    private const string TestName = nameof(Minio);

    [Test]
    public async Task DefaultCommandAsync_WhenBucketExists_ReturnsTrue(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var client = IMinioClient.Mock();
        _ = client.BucketExistsAsync(Any(), Any()).Returns(true);

        // Act
        var result = await MinioHealthCheck.DefaultCommandAsync(client, "test-bucket", cancellationToken);

        // Assert
        _ = await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task DefaultCommandAsync_WhenBucketDoesNotExist_ReturnsFalse(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var client = IMinioClient.Mock();
        _ = client.BucketExistsAsync(Any(), Any()).Returns(false);

        // Act
        var result = await MinioHealthCheck.DefaultCommandAsync(client, "non-existing-bucket", cancellationToken);

        // Assert
        _ = await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task CheckHealthAsync_WhenCommandReturnsFalse_ShouldReturnUnhealthyWithMessage(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var client = IMinioClient.Mock();
        var options = new MinioOptions
        {
            KeyedService = null,
            BucketName = "test-bucket",
            Timeout = 1000,
            CommandAsync = async (_, _, cancellationToken) =>
            {
                await Task.Delay(0, cancellationToken);
                return false;
            },
        };

        var optionsMonitor = IOptionsMonitor<MinioOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IMinioClient>(client);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new MinioHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        var result = await healthCheck.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That(result.Description)
                .IsEqualTo($"{TestName}: The Minio command did not return a valid result.");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenCommandReturnsTrue_ShouldReturnHealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var client = IMinioClient.Mock();
        var options = new MinioOptions
        {
            KeyedService = null,
            BucketName = "test-bucket",
            Timeout = 1000,
            CommandAsync = async (_, _, cancellationToken) =>
            {
                await Task.Delay(0, cancellationToken);
                return true;
            },
        };

        var optionsMonitor = IOptionsMonitor<MinioOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);

        var serviceCollection = new ServiceCollection();
        _ = serviceCollection.AddSingleton<IMinioClient>(client);
        var serviceProvider = serviceCollection.BuildServiceProvider();

        var healthCheck = new MinioHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        var result = await healthCheck.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Healthy");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenServerAnswersUnexpectedStatus_ShouldReportStatus(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new ServiceUnavailableHandler();
        using var httpClient = new HttpClient(handler);
#pragma warning disable CA2000 // Every call returns the same instance
        using var client = new MinioClient()
            .WithEndpoint("127.0.0.1:9000")
            .WithCredentials("test", "test")
            .WithHttpClient(httpClient)
            .Build();
#pragma warning restore CA2000

        var optionsMonitor = IOptionsMonitor<MinioOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new MinioOptions { BucketName = "test-bucket", Timeout = 10_000 });
        await using var serviceProvider = new ServiceCollection()
            .AddSingleton<IMinioClient>(client)
            .BuildServiceProvider();
        var healthCheck = new MinioHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };

        // Act
        var result = await healthCheck.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Exception).IsTypeOf<InvalidOperationException>();
            _ = await Assert.That(result.Exception!.Message).Contains("unexpected HTTP status");
        }
    }

    private sealed class ServiceUnavailableHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { RequestMessage = request }
            );
        }
    }
}
