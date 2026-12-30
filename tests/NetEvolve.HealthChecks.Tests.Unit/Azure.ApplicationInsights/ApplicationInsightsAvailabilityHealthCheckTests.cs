namespace NetEvolve.HealthChecks.Tests.Unit.Azure.ApplicationInsights;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.ApplicationInsights;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
using OpenTelemetry;
using OpenTelemetry.Logs;

[TestGroup($"{nameof(Azure)}.{nameof(ApplicationInsights)}")]
public sealed class ApplicationInsightsAvailabilityHealthCheckTests
{
    private const string InstrumentationKey = "00000000-0000-0000-0000-000000000001";
    private const string Accepted = """{"itemsReceived":1,"itemsAccepted":1,"errors":[]}""";
    private const string Rejected =
        """{"itemsReceived":1,"itemsAccepted":0,"errors":[{"index":0,"statusCode":400,"message":"Rejected"}]}""";

    [Test]
    [Arguments(200, Accepted)]
    [Arguments(401, "")]
    [Arguments(403, "")]
    public async Task CheckHealthAsync_WhenIngestionIsReachable_ShouldBeHealthy(
        int statusCode,
        string body,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var ingestion = await StartIngestionAsync(statusCode, body, cancellationToken);

        // Act
        var entry = await CheckAsync(CreateConnectionString(ingestion), cancellationToken);

        // Assert
        _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Healthy);
    }

    [Test]
    [Arguments(206, Rejected)]
    [Arguments(307, "")]
    [Arguments(400, Rejected)]
    [Arguments(429, "")]
    [Arguments(439, "")]
    [Arguments(500, "")]
    public async Task CheckHealthAsync_WhenIngestionRejectsTelemetry_ShouldBeUnhealthy(
        int statusCode,
        string body,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var ingestion = await StartIngestionAsync(statusCode, body, cancellationToken);

        // Act
        var entry = await CheckAsync(CreateConnectionString(ingestion), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That(entry.Description)
                .IsEqualTo($"Test: The ingestion endpoint rejected the telemetry with status code {statusCode}.");
            _ = await Assert.That(entry.Exception).IsNull();
        }
    }

    [Test]
    [Arguments(Rejected)]
    [Arguments("<html>Sign in</html>")]
    public async Task CheckHealthAsync_WhenIngestionDoesNotConfirmTheTelemetry_ShouldBeUnhealthy(
        string body,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var ingestion = await StartIngestionAsync(StatusCodes.Status200OK, body, cancellationToken);

        // Act
        var entry = await CheckAsync(CreateConnectionString(ingestion), cancellationToken);

        // Assert
        _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
    }

    [Test]
    [Arguments($"InstrumentationKey={InstrumentationKey};IngestionEndpoint=http://127.0.0.1:1/")]
    [Arguments($"InstrumentationKey={InstrumentationKey};IngestionEndpoint=invalid")]
    [Arguments("IngestionEndpoint=http://127.0.0.1:1/")]
    [Arguments(InstrumentationKey)]
    public async Task CheckHealthAsync_WhenIngestionCannotBeReached_ShouldBeUnhealthyWithoutTheKey(
        string connectionString,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Act
        var entry = await CheckAsync(connectionString, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That($"{entry.Description} {entry.Exception}")
                .DoesNotContain(InstrumentationKey, StringComparison.Ordinal);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenIngestionIsSlow_ShouldBeDegraded(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var ingestion = await LocalHttpServer.StartAsync(
            async context =>
            {
                await Task.Delay(500, context.RequestAborted);
                await context.Response.WriteAsync(Accepted, context.RequestAborted);
            },
            cancellationToken
        );

        // Act
        var entry = await CheckAsync(CreateConnectionString(ingestion), cancellationToken, timeout: 1);

        // Assert
        _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Degraded);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCallerCancels_ShouldThrowOperationCanceledException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await using var ingestion = await LocalHttpServer.StartAsync(
            async context =>
            {
                await cancellation.CancelAsync();
                await Task.Delay(Timeout.Infinite, context.RequestAborted);
            },
            cancellationToken
        );

        // Act
        async Task Act() => _ = await CheckAsync(CreateConnectionString(ingestion), cancellation.Token);

        // Assert
        _ = await Assert.That(Act).Throws<OperationCanceledException>();
    }

    // The expected format is the one of Azure.Monitor.OpenTelemetry.Exporter.
    [Test]
    public async Task CheckHealthAsync_WhenCalled_ShouldSendOneEventInTheFormatOfTheExporter(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var requests = new ConcurrentQueue<(string Target, string? ContentType, string Body)>();
        await using var ingestion = await StartIngestionAsync(requests, cancellationToken);

        // Act
        _ = await CheckAsync(CreateConnectionString(ingestion), cancellationToken);

        // Assert
        var (target, contentType, body) = await Assert.That(requests).HasSingleItem();
        using var document = JsonDocument.Parse(body);
        var telemetry = document.RootElement;
        var data = telemetry.GetProperty("data");
        var baseData = data.GetProperty("baseData");
        using (Assert.Multiple())
        {
            _ = await Assert.That(target).IsEqualTo("POST /v2.1/track");
            _ = await Assert.That(contentType).IsEqualTo("application/json");
            _ = await Assert.That(telemetry.GetProperty("name").GetString()).IsEqualTo("Event");
            _ = await Assert.That(telemetry.GetProperty("iKey").GetString()).IsEqualTo(InstrumentationKey);
            _ = await Assert.That(telemetry.GetProperty("time").TryGetDateTimeOffset(out _)).IsTrue();
            _ = await Assert.That(data.GetProperty("baseType").GetString()).IsEqualTo("EventData");
            _ = await Assert.That(baseData.GetProperty("ver").GetInt32()).IsEqualTo(2);
            _ = await Assert.That(baseData.GetProperty("name").GetString()).IsEqualTo("HealthCheck");
            _ = await Assert
                .That(baseData.GetProperty("properties").GetProperty("HealthCheckName").GetString())
                .IsEqualTo("Test");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenModeIsServiceProvider_ShouldNotFlushTheTelemetryOfTheApplication(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var ingestion = await StartIngestionAsync(StatusCodes.Status200OK, Accepted, cancellationToken);
        using var processor = new FlushRecorder();
        using var configuration = new TelemetryConfiguration
        {
            ConnectionString = CreateConnectionString(ingestion),
            DisableOfflineStorage = true,
            EnableLiveMetrics = false,
        };
        configuration.ConfigureOpenTelemetryBuilder(builder =>
            builder.WithLogging(logging => logging.AddProcessor(processor))
        );
        var client = new TelemetryClient(configuration);

        // Act
        var entry = await CheckAsync(
            options => options.Mode = ApplicationInsightsClientCreationMode.ServiceProvider,
            services => services.AddSingleton(client),
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(processor.IsFlushed).IsFalse();
        }
    }

    [Test]
    [NotInParallel]
    public async Task CheckHealthAsync_WhenOnlyTheEnvironmentVariableIsSet_ShouldUseIt(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        const string variable = "APPLICATIONINSIGHTS_CONNECTION_STRING";
        await using var ingestion = await StartIngestionAsync(StatusCodes.Status200OK, Accepted, cancellationToken);
        var previous = Environment.GetEnvironmentVariable(variable);
        Environment.SetEnvironmentVariable(variable, CreateConnectionString(ingestion));

        try
        {
            // Act
            var entry = await CheckAsync(
                options => options.Mode = ApplicationInsightsClientCreationMode.ServiceProvider,
                services =>
                    services
                        .AddSingleton(_ => new TelemetryConfiguration { EnableLiveMetrics = false })
                        .AddSingleton<TelemetryClient>(),
                cancellationToken
            );

            // Assert
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Healthy);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, previous);
        }
    }

    [Test]
    [Arguments(ApplicationInsightsClientCreationMode.ConnectionString)]
    [Arguments(ApplicationInsightsClientCreationMode.InstrumentationKey)]
    public async Task CheckHealthAsync_WhenConfigurationIsCustomized_ShouldUseItsConnectionString(
        ApplicationInsightsClientCreationMode mode,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var ingestion = await StartIngestionAsync(StatusCodes.Status200OK, Accepted, cancellationToken);

        // Act
        var entry = await CheckAsync(
            options =>
            {
                options.Mode = mode;
                options.ConnectionString = $"InstrumentationKey={InstrumentationKey}";
                options.InstrumentationKey = InstrumentationKey;
                options.ConfigureConfiguration = configuration =>
                    configuration.ConnectionString += $";IngestionEndpoint={ingestion.GetAddress()}/";
            },
            _ => { },
            cancellationToken
        );

        // Assert
        _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Healthy);
    }

    [Test]
    public async Task CheckHealthAsync_WhenIngestionRedirects_ShouldSendTheTelemetryToTheTarget(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        const string target = "https://westus-0.in.applicationinsights.azure.com/v2.1/track";
        using var handler = new StubHandler(uri =>
            uri.AbsoluteUri == target
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Accepted) }
                : CreateRedirect(target)
        );

        // Act
        var entry = await CheckAsync("https://eastus-0.in.applicationinsights.azure.com/", handler, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(handler.Bodies.Count).IsEqualTo(2);
            _ = await Assert.That(handler.Bodies[1]).IsEqualTo(handler.Bodies[0]);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenIngestionRedirectsForever_ShouldBeUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new StubHandler(uri => CreateRedirect(uri.AbsoluteUri));

        // Act
        var entry = await CheckAsync("https://ingestion.example/", handler, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(handler.Bodies.Count).IsEqualTo(10);
        }
    }

    [Test]
    [Arguments("https://a.example/", null, false)]
    [Arguments("https://a.example/", "/v2.1/track", false)]
    [Arguments("https://a.example/", "http://a.example/track", false)]
    [Arguments("https://a.example/", "https://a.example/track", true)]
    [Arguments("http://a.example/", "https://a.example/track", false)]
    [Arguments("https://a.example/", "https://a.example:8443/track", false)]
    [Arguments("https://a.example/", "https://b.example/track", false)]
    [Arguments("https://dc.services.visualstudio.com/", "https://eu.services.visualstudio.com/track", true)]
    [Arguments("https://dc.services.visualstudio.com/", "https://login.example/track", false)]
    [Arguments("https://dc.services.visualstudio.com/", "https://eu.services.visualstudio.com:8443/track", false)]
    [Arguments("https://dc.services.visualstudio.com:8443/", "https://eu.services.visualstudio.com/track", false)]
    public async Task IsTrustedRedirect_WhenCalled_ShouldFollowTheRulesOfTheExporter(
        string current,
        string? target,
        bool expected
    )
    {
        // Act
        var isTrusted = ApplicationInsightsAvailabilityHealthCheck.IsTrustedRedirect(
            new Uri(current),
            target is null ? null : new Uri(target, target[0] == '/' ? UriKind.Relative : UriKind.Absolute)
        );

        // Assert
        _ = await Assert.That(isTrusted).IsEqualTo(expected);
    }

    [Test]
    [Arguments("", "https://dc.services.visualstudio.com/v2.1/track")]
    [Arguments(
        "IngestionEndpoint=https://a.example/path/;EndpointSuffix=b.example",
        "https://a.example/path/v2.1/track"
    )]
    [Arguments("EndpointSuffix=b.example", "https://dc.b.example/v2.1/track")]
    [Arguments("EndpointSuffix=b.example;Location=westus2", "https://westus2.dc.b.example/v2.1/track")]
    public async Task GetTrackUri_WhenCalled_ShouldFollowTheConnectionStringSpecification(
        string connectionString,
        string expected
    )
    {
        // Act
        var uri = ApplicationInsightsAvailabilityHealthCheck.GetTrackUri(
            new DbConnectionStringBuilder { ConnectionString = connectionString }
        );

        // Assert
        _ = await Assert.That(uri.AbsoluteUri).IsEqualTo(expected);
    }

    private static string CreateConnectionString(WebApplication ingestion) =>
        $"InstrumentationKey={InstrumentationKey};IngestionEndpoint={ingestion.GetAddress()}/";

    private static HttpResponseMessage CreateRedirect(string target) =>
        new HttpResponseMessage(HttpStatusCode.PermanentRedirect) { Headers = { Location = new Uri(target) } };

    private static Task<WebApplication> StartIngestionAsync(
        int statusCode,
        string body,
        CancellationToken cancellationToken
    ) =>
        LocalHttpServer.StartAsync(
            context =>
            {
                context.Response.StatusCode = statusCode;
                context.Response.Headers.Location = $"http://{context.Request.Host}/redirected";
                return context.Response.WriteAsync(body, context.RequestAborted);
            },
            cancellationToken
        );

    private static Task<WebApplication> StartIngestionAsync(
        ConcurrentQueue<(string Target, string? ContentType, string Body)> requests,
        CancellationToken cancellationToken
    ) =>
        LocalHttpServer.StartAsync(
            async context =>
            {
                using var reader = new StreamReader(context.Request.Body);
                requests.Enqueue(
                    (
                        $"{context.Request.Method} {context.Request.Path}",
                        context.Request.ContentType,
                        await reader.ReadToEndAsync(context.RequestAborted)
                    )
                );
                await context.Response.WriteAsync(Accepted, context.RequestAborted);
            },
            cancellationToken
        );

    private static Task<HealthReportEntry> CheckAsync(
        string connectionString,
        CancellationToken cancellationToken,
        int timeout = 10_000
    ) =>
        CheckAsync(
            options =>
            {
                options.Mode = ApplicationInsightsClientCreationMode.ConnectionString;
                options.ConnectionString = connectionString;
                options.Timeout = timeout;
            },
            _ => { },
            cancellationToken
        );

    private static Task<HealthReportEntry> CheckAsync(
        string endpoint,
        StubHandler handler,
        CancellationToken cancellationToken
    ) =>
        CheckAsync(
            options =>
            {
                options.Mode = ApplicationInsightsClientCreationMode.ConnectionString;
                options.ConnectionString = $"InstrumentationKey={InstrumentationKey};IngestionEndpoint={endpoint}";
            },
            services =>
                services
                    .AddHttpClient(ApplicationInsightsAvailabilityHealthCheck.HttpClientName)
                    .ConfigurePrimaryHttpMessageHandler(() => handler),
            cancellationToken
        );

    private static async Task<HealthReportEntry> CheckAsync(
        Action<ApplicationInsightsAvailabilityOptions> configure,
        Action<IServiceCollection> configureServices,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection().Build())
            .AddHealthChecks()
            .AddApplicationInsightsAvailability("Test", options =>
            {
                options.Timeout = 10_000;
                configure(options);
            });
        configureServices(services);
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        return report.Entries["Test"];
    }

    private sealed class FlushRecorder : BaseProcessor<LogRecord>
    {
        public bool IsFlushed { get; private set; }

        protected override bool OnForceFlush(int timeoutMilliseconds) => IsFlushed = true;
    }

    private sealed class StubHandler(Func<Uri, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return respond(request.RequestUri!);
        }
    }
}
