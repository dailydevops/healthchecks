namespace NetEvolve.HealthChecks.Tests.Unit.Azure.MonitorLogs;

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Core.Pipeline;
using global::Azure.Monitor.Query.Logs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.MonitorLogs;

[TestGroup($"{nameof(Azure)}.{nameof(MonitorLogs)}")]
public sealed class MonitorLogsAvailableHealthCheckTests
{
    [Test]
    [Arguments(ClientCreationMode.DefaultAzureCredentials, 200, HealthStatus.Healthy)]
    [Arguments(ClientCreationMode.DefaultAzureCredentials, 404, HealthStatus.Unhealthy)]
    [Arguments(ClientCreationMode.DefaultAzureCredentials, 403, HealthStatus.Unhealthy)]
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
            options.ServiceUri = new Uri("https://unit-test.invalid");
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
        var clientOptions = new LogsQueryClientOptions { Transport = new HttpClientTransport(httpClient) };
        var client = new LogsQueryClient(
            new Uri("https://unit-test.invalid"),
            new FakeTokenCredential(),
            clientOptions
        );
        await using var serviceProvider = CreateServiceProvider(
            options =>
            {
                options.Mode = ClientCreationMode.ServiceProvider;
                options.KeyedService = key;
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
            _ = await Assert.That(handler.LastRequestUri?.AbsolutePath).IsEqualTo("/v1/workspaces/workspace/query");
            _ = await Assert.That(handler.LastRequestBody).Contains("print 1");
        }
    }

    private static ServiceProvider CreateServiceProvider(
        Action<MonitorLogsAvailableOptions> configure,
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
            .AddAzureMonitorLogs("test", options =>
            {
                options.Timeout = Timeout.Infinite;
                options.WorkspaceId = "workspace";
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

        public Uri? LastRequestUri { get; private set; }

        public string? LastRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            CallCount++;
            LastRequestUri = request.RequestUri;
            LastRequestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(
                    """{"tables":[{"name":"PrimaryResult","columns":[{"name":"print_0","type":"long"}],"rows":[[1]]}]}""",
                    Encoding.UTF8,
                    "application/json"
                ),
            };
        }
    }
}
