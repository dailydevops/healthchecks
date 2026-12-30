namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Files;

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Core.Pipeline;
using global::Azure.Storage.Files.Shares;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Files;

[TestGroup($"{nameof(Azure)}.{nameof(Files)}")]
public sealed class FileShareAvailableHealthCheckTests
{
    [Test]
    [Arguments(ClientCreationMode.DefaultAzureCredentials, 200, HealthStatus.Healthy)]
    [Arguments(ClientCreationMode.ConnectionString, 200, HealthStatus.Healthy)]
    [Arguments(ClientCreationMode.SharedKey, 200, HealthStatus.Healthy)]
    [Arguments(ClientCreationMode.AzureSasCredential, 200, HealthStatus.Healthy)]
    [Arguments(ClientCreationMode.AzureSasCredential, 404, HealthStatus.Unhealthy)]
    [Arguments(ClientCreationMode.AzureSasCredential, 403, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenClientIsCreated_ReturnsExpectedAndReusesClient(
        ClientCreationMode mode,
        int statusCode,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new StubHandler((HttpStatusCode)statusCode);
        using var httpClient = new HttpClient(handler);
        var createdClients = 0;
        await using var serviceProvider = CreateServiceProvider(options =>
        {
            options.Mode = mode;
            options.ServiceUri = new Uri("https://unit-test.local/?sv=2024-11-04&sig=test");
            options.ShareName = "test";
            options.AccountName = "test";
            options.AccountKey = "dGVzdA==";
            options.ConnectionString =
                "DefaultEndpointsProtocol=https;AccountName=test;AccountKey=dGVzdA==;EndpointSuffix=core.windows.net";
            options.ConfigureClientOptions = clientOptions =>
            {
                createdClients++;
                clientOptions.Transport = new HttpClientTransport(httpClient);
                clientOptions.Retry.MaxRetries = 0;
            };
        });
        var service = serviceProvider.GetRequiredService<HealthCheckService>();

        // Act
        var first = await service.CheckHealthAsync(cancellationToken);
        var second = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(first.Status).IsEqualTo(expected);
            _ = await Assert.That(second.Status).IsEqualTo(expected);
            _ = await Assert.That(createdClients).IsEqualTo(1);
            _ = await Assert.That(handler.CallCount).IsEqualTo(2);
        }
    }

    [Test]
    [Arguments(null)]
    [Arguments("key")]
    public async Task CheckHealthAsync_WhenModeServiceProvider_UsesRegisteredClient(
        string? key,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new StubHandler(HttpStatusCode.OK);
        using var httpClient = new HttpClient(handler);
        var clientOptions = new ShareClientOptions { Transport = new HttpClientTransport(httpClient) };
        var client = new ShareServiceClient(new Uri("https://unit-test.local"), clientOptions);
        await using var serviceProvider = CreateServiceProvider(
            options =>
            {
                options.Mode = ClientCreationMode.ServiceProvider;
                options.KeyedService = key;
                options.ShareName = "test";
            },
            services => key is null ? services.AddSingleton(client) : services.AddKeyedSingleton(key, client)
        );

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(handler.CallCount).IsEqualTo(1);
        }
    }

    private static ServiceProvider CreateServiceProvider(
        Action<FileShareAvailableOptions> configure,
        Func<IServiceCollection, IServiceCollection>? register = null
    )
    {
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<TokenCredential>(new FakeTokenCredential());
        _ = register?.Invoke(services);
        _ = services
            .AddHealthChecks()
            .AddFileShareAvailability("test", options =>
            {
                options.Timeout = Timeout.Infinite;
                configure(options);
            });

        return services.BuildServiceProvider();
    }

    private sealed class FakeTokenCredential : TokenCredential
    {
        private static readonly AccessToken _token = new("test", DateTimeOffset.MaxValue);

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            _token;

        public override ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken
        ) => ValueTask.FromResult(_token);
    }

    private sealed class StubHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            CallCount++;
            return Task.FromResult(
                new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent(string.Empty, Encoding.UTF8, "application/json"),
                }
            );
        }
    }
}
