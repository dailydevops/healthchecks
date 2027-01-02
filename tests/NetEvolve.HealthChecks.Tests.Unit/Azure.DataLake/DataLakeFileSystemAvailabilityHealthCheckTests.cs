namespace NetEvolve.HealthChecks.Tests.Unit.Azure.DataLake;

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core.Pipeline;
using global::Azure.Storage;
using global::Azure.Storage.Files.DataLake;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.DataLake;

[TestGroup($"{nameof(Azure)}.{nameof(DataLake)}")]
public sealed class DataLakeFileSystemAvailabilityHealthCheckTests
{
    [Test]
    [Arguments(200, HealthStatus.Healthy)]
    [Arguments(404, HealthStatus.Unhealthy)]
    [Arguments(403, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_Always_ShouldOnlyRequestFirstPageOfPaths(
        int statusCode,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new StubHandler((HttpStatusCode)statusCode);
        using var httpClient = new HttpClient(handler);
        var clientOptions = new DataLakeClientOptions { Transport = new HttpClientTransport(httpClient) };
        clientOptions.Retry.MaxRetries = 0;
        var client = new DataLakeServiceClient(
            new Uri("http://account.dfs.unit-test.invalid"),
            new StorageSharedKeyCredential("account", Convert.ToBase64String(new byte[32])),
            clientOptions
        );
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).AddSingleton(client);
        _ = services
            .AddHealthChecks()
            .AddDataLakeFileSystemAvailability("test", options =>
            {
                options.FileSystemName = "test";
                options.Mode = DataLakeClientCreationMode.ServiceProvider;
                options.Timeout = Timeout.Infinite;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(expected);
            _ = await Assert.That(handler.CallCount).IsEqualTo(1);
            _ = await Assert.That(handler.LastRequestUri?.Host).IsEqualTo("account.dfs.unit-test.invalid");
            _ = await Assert.That(handler.LastRequestUri?.AbsolutePath).IsEqualTo("/test");
            _ = await Assert.That(handler.LastRequestUri?.Query).Contains("resource=filesystem");
            _ = await Assert.That(handler.LastRequestUri?.Query).Contains("maxResults=1");
        }
    }

    private sealed class StubHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            CallCount++;
            LastRequestUri = request.RequestUri;
            return Task.FromResult(
                new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent("""{"paths":[]}""", Encoding.UTF8, "application/json"),
                }
            );
        }
    }
}
