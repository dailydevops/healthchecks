namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using global::Azure.Messaging.EventHubs.Producer;
using global::Azure.Storage.Blobs;
using global::Azure.Storage.Blobs.Models;
using global::Confluent.Kafka;
using global::Garnet.client;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.HealthChecks.Apache.Kafka;
using NetEvolve.HealthChecks.Apache.Solr;
using NetEvolve.HealthChecks.Azure.ApplicationInsights;
using NetEvolve.HealthChecks.Azure.Blobs;
using NetEvolve.HealthChecks.Azure.EventHubs;
using NetEvolve.HealthChecks.Garnet;
using NetEvolve.HealthChecks.Redis;
using NetEvolve.HealthChecks.Redpanda;
using SolrNet;
using StackExchange.Redis;

public sealed class KeyedServiceResolutionTests
{
    private const string Key = "keyed";
    private const string Unkeyed = "unkeyed";
    private const string TestName = "Test";

    [Test]
    [Arguments(null, Unkeyed)]
    [Arguments("", Unkeyed)]
    [Arguments(Key, Key)]
    public async Task CheckHealthAsync_WhenClientIsResolved_UsesTheConfiguredRegistration(
        string? keyedService,
        string expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange, Act
        var used = new[] { await ResolveAsync<IProducer<string, string>>(checks => checks.AddKafka(TestName, options =>
                    {
                        options.Topic = "test";
                        options.KeyedService = keyedService;
                    }), cancellationToken), await ResolveAsync<IProducer<string, string>>(checks => checks.AddRedpanda(TestName, options =>
                    {
                        options.Topic = "test";
                        options.KeyedService = keyedService;
                    }), cancellationToken), await ResolveAsync<IConnectionMultiplexer>(checks => checks.AddRedis(TestName, options => options.KeyedService = keyedService), cancellationToken), await ResolveAsync<GarnetClient>(checks => checks.AddGarnet(TestName, options => options.KeyedService = keyedService), cancellationToken), await ResolveAsync<ISolrBasicReadOnlyOperations<string>>(checks => checks.AddSolr(TestName, options => options.KeyedService = keyedService), cancellationToken), await ResolveAsync<EventHubProducerClient>(checks => checks.AddAzureEventHubs(TestName, options =>
                    {
                        options.Mode = NetEvolve.HealthChecks.Azure.EventHubs.ClientCreationMode.ServiceProvider;
                        options.EventHubName = "test";
                        options.KeyedService = keyedService;
                    }), cancellationToken) };

        // Assert
        using (Assert.Multiple())
        {
            foreach (var message in used)
            {
                _ = await Assert.That(message).IsEqualTo(expected);
            }
        }
    }

    [Test]
    [Arguments(null, Unkeyed)]
    [Arguments(Key, Key)]
    public async Task CheckHealthAsync_WhenBlobClientIsResolved_UsesTheConfiguredRegistration(
        string? keyedService,
        string expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        static void Register(IServiceCollection services) =>
            services
                .AddSingleton<BlobServiceClient>(new FakeBlobServiceClient(Unkeyed))
                .AddKeyedSingleton<BlobServiceClient>(Key, new FakeBlobServiceClient(Key));

        // Act
        var container = await HealthCheckRunner.RunAsync(
            checks =>
                Register(
                    checks
                        .AddBlobContainerAvailability(TestName, options =>
                        {
                            options.Mode = BlobClientCreationMode.ServiceProvider;
                            options.ContainerName = "test";
                            options.KeyedService = keyedService;
                        })
                        .Services
                ),
            cancellationToken
        );
        var service = await HealthCheckRunner.RunAsync(
            checks =>
                Register(
                    checks
                        .AddBlobServiceAvailability(TestName, options =>
                        {
                            options.Mode = BlobClientCreationMode.ServiceProvider;
                            options.KeyedService = keyedService;
                        })
                        .Services
                ),
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(container.Exception?.Message).IsEqualTo(expected);
            _ = await Assert.That(service.Exception?.Message).IsEqualTo(expected);
        }
    }

    [Test]
    [Arguments(null, HealthStatus.Unhealthy)]
    [Arguments(Key, HealthStatus.Healthy)]
    public async Task CheckHealthAsync_WhenTelemetryClientIsResolved_UsesTheConfiguredRegistration(
        string? keyedService,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // Only the endpoint of the keyed client accepts the telemetry.
        await using var rejecting = await LocalHttpServer.StartAsync(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return Task.CompletedTask;
            },
            cancellationToken
        );
        await using var accepting = await LocalHttpServer.StartAsync(
            context => context.Response.WriteAsync("""{"itemsAccepted":1}""", context.RequestAborted),
            cancellationToken
        );
        using var unkeyedConfiguration = CreateTelemetryConfiguration(rejecting);
        using var keyedConfiguration = CreateTelemetryConfiguration(accepting);

        // Act
        var entry = await HealthCheckRunner.RunAsync(
            checks =>
                checks
                    .AddApplicationInsightsAvailability(TestName, options =>
                    {
                        options.Mode = ApplicationInsightsClientCreationMode.ServiceProvider;
                        options.KeyedService = keyedService;
                        options.Timeout = 10_000;
                    })
                    .Services.AddSingleton(new TelemetryClient(unkeyedConfiguration))
                    .AddKeyedSingleton(Key, new TelemetryClient(keyedConfiguration)),
            cancellationToken
        );

        // Assert
        _ = await Assert.That(entry.Status).IsEqualTo(expected);
    }

    [Test]
    public async Task CheckHealthAsync_WhenKeyedClientIsMissing_DoesNotFallBackToTheUnkeyedClient(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange, Act
        var entry = await HealthCheckRunner.RunAsync(
            checks =>
                checks
                    .AddBlobContainerAvailability(TestName, options =>
                    {
                        options.Mode = BlobClientCreationMode.ServiceProvider;
                        options.ContainerName = "test";
                        options.KeyedService = Key;
                    })
                    .Services.AddSingleton<BlobServiceClient>(new FakeBlobServiceClient(Unkeyed)),
            cancellationToken
        );

        // Assert
        _ = await Assert.That(entry.Exception?.Message).Contains("No service of type `BlobServiceClient`");
    }

    /// <summary>
    /// Returns which of the two registrations of <typeparamref name="TClient"/> the health check resolved.
    /// </summary>
    private static async Task<string?> ResolveAsync<TClient>(
        Action<IHealthChecksBuilder> register,
        CancellationToken cancellationToken
    )
        where TClient : class
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entry = await HealthCheckRunner.RunAsync(
            checks =>
            {
                register(checks);
                _ = checks
                    .Services.AddSingleton<TClient>(_ => throw new InvalidOperationException(Unkeyed))
                    .AddKeyedSingleton<TClient>(Key, (_, _) => throw new InvalidOperationException(Key));
            },
            cancellationToken
        );

        return entry.Exception?.Message;
    }

    private static TelemetryConfiguration CreateTelemetryConfiguration(WebApplication ingestion) =>
        new TelemetryConfiguration
        {
            ConnectionString =
                $"InstrumentationKey=00000000-0000-0000-0000-000000000001;IngestionEndpoint={ingestion.GetAddress()}",
        };

    private sealed class FakeBlobServiceClient(string registration) : BlobServiceClient
    {
        public override BlobContainerClient GetBlobContainerClient(string blobContainerName) =>
            throw new InvalidOperationException(registration);

        public override AsyncPageable<BlobContainerItem> GetBlobContainersAsync(
            BlobContainerTraits traits = BlobContainerTraits.None,
            BlobContainerStates states = BlobContainerStates.None,
            string? prefix = null,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException(registration);
    }
}
