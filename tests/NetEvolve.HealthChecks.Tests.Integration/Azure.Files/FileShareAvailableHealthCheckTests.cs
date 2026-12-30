namespace NetEvolve.HealthChecks.Tests.Integration.Azure.Files;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Files;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

// There is no emulator for Azure Files, a mock server simulates the responses.
[TestGroup($"{nameof(Azure)}.{nameof(Files)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<FileShareMock>(Shared = SharedType.PerClass)]
public class FileShareAvailableHealthCheckTests : HealthCheckTestBase
{
    private readonly FileShareMock _server;

    public FileShareAvailableHealthCheckTests(FileShareMock server) => _server = server;

    [Test]
    public async Task AddFileShareAvailability_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddFileShareAvailability("FilesServiceProviderUnhealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.ShareName = "test-share";
                });
            },
            HealthStatus.Unhealthy, // No ShareServiceClient registered
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddFileShareAvailability_UseConfiguration_ModeDefaultAzureCredentials_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddFileShareAvailability("FilesConfigurationUnhealthy"),
            HealthStatus.Unhealthy, // No address configured
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AzureFileShare:FilesConfigurationUnhealthy:ShareName", "test-share" },
                    {
                        "HealthChecks:AzureFileShare:FilesConfigurationUnhealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddFileShareAvailability_UseOptions_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddFileShareAvailability("FilesServiceProviderHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.ShareName = "test-share";
                    options.Timeout = 10_000;
                }),
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddFileShareAvailability_UseOptions_ModeServiceProvider_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddFileShareAvailability("FilesKeyedServiceHealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.KeyedService = "files";
                    options.ShareName = "test-share";
                    options.Timeout = 10_000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton("files", (_, _) => _server.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddFileShareAvailability_UseOptions_ModeServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddFileShareAvailability("FilesServiceProviderDegraded", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.ShareName = "test-share";
                    options.Timeout = 0;
                }),
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddFileShareAvailability_UseOptions_ModeServiceProvider_WhenShareMissing_Unhealthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddFileShareAvailability("FilesShareMissing", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.ShareName = "missing-share";
                    options.Timeout = 10_000;
                }), HealthStatus.Unhealthy, serviceBuilder: services => services.AddSingleton(_ => _server.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddFileShareAvailability_UseConfiguration_ModeConnectionString_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddFileShareAvailability("FilesConnectionStringHealthy", options =>
                {
                    options.ConfigureClientOptions = _server.Configure;
                }),
            HealthStatus.Healthy,
            config: config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:AzureFileShare:FilesConnectionStringHealthy:Mode",
                            nameof(ClientCreationMode.ConnectionString)
                        },
                        { "HealthChecks:AzureFileShare:FilesConnectionStringHealthy:ShareName", "test-share" },
                        { "HealthChecks:AzureFileShare:FilesConnectionStringHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:AzureFileShare:FilesConnectionStringHealthy:ConnectionString",
                            $"DefaultEndpointsProtocol=https;AccountName={FileShareMock.AccountName};AccountKey={FileShareMock.AccountKey};EndpointSuffix=core.windows.net"
                        },
                    }
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddFileShareAvailability_UseConfiguration_ModeSharedKey_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddFileShareAvailability("FilesSharedKeyHealthy", options =>
                {
                    options.ConfigureClientOptions = _server.Configure;
                }),
            HealthStatus.Healthy,
            config: config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:AzureFileShare:FilesSharedKeyHealthy:Mode",
                            nameof(ClientCreationMode.SharedKey)
                        },
                        { "HealthChecks:AzureFileShare:FilesSharedKeyHealthy:ShareName", "test-share" },
                        { "HealthChecks:AzureFileShare:FilesSharedKeyHealthy:Timeout", "10000" },
                        { "HealthChecks:AzureFileShare:FilesSharedKeyHealthy:ServiceUri", FileShareMock.ServiceUri },
                        { "HealthChecks:AzureFileShare:FilesSharedKeyHealthy:AccountName", FileShareMock.AccountName },
                        { "HealthChecks:AzureFileShare:FilesSharedKeyHealthy:AccountKey", FileShareMock.AccountKey },
                    }
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddFileShareAvailability_UseOptions_ModeAzureSasCredential_Healthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddFileShareAvailability("FilesSasHealthy", options =>
                {
                    options.Mode = ClientCreationMode.AzureSasCredential;
                    options.ServiceUri = new Uri($"{FileShareMock.ServiceUri}?sv=2025-01-05&sig=valid");
                    options.ShareName = "test-share";
                    options.Timeout = 10_000;
                    options.ConfigureClientOptions = _server.Configure;
                }), HealthStatus.Healthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddFileShareAvailability_UseOptions_ModeAzureSasCredential_WhenRejected_Unhealthy(
        CancellationToken cancellationToken = default
    ) => await RunAndVerify(healthChecks => healthChecks.AddFileShareAvailability("FilesSasRejected", options =>
                {
                    options.Mode = ClientCreationMode.AzureSasCredential;
                    options.ServiceUri = new Uri($"{FileShareMock.ServiceUri}?sv=2025-01-05&sig=invalid");
                    options.ShareName = "test-share";
                    options.Timeout = 10_000;
                    options.ConfigureClientOptions = _server.Configure;
                }), HealthStatus.Unhealthy, clearJToken: RemoveMessage, cancellationToken: cancellationToken);

    [Test]
    public async Task AddFileShareAvailability_UseConfiguration_ModeDefaultAzureCredentials_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddFileShareAvailability("FilesTokenHealthy", options =>
                {
                    options.ConfigureClientOptions = _server.Configure;
                }),
            HealthStatus.Healthy,
            config: config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:AzureFileShare:FilesTokenHealthy:Mode",
                            nameof(ClientCreationMode.DefaultAzureCredentials)
                        },
                        { "HealthChecks:AzureFileShare:FilesTokenHealthy:ShareName", "test-share" },
                        { "HealthChecks:AzureFileShare:FilesTokenHealthy:Timeout", "10000" },
                        { "HealthChecks:AzureFileShare:FilesTokenHealthy:ServiceUri", FileShareMock.ServiceUri },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<TokenCredential>(
                    DelegatedTokenCredential.Create(
                        (context, _) => new AccessToken(context.Scopes[0], DateTimeOffset.MaxValue)
                    )
                ),
            cancellationToken: cancellationToken
        );

    // The message contains random values, for example the id of the request.
    private static Argon.JToken? RemoveMessage(Argon.JToken? token)
    {
        token?["results"]?[0]?["exception"]?["message"]?.Parent?.Remove();
        return token;
    }
}
