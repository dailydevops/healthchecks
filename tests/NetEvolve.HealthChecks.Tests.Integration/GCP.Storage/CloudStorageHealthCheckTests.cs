namespace NetEvolve.HealthChecks.Tests.Integration.GCP.Storage;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.Storage;

[TestGroup($"{nameof(GCP)}.{nameof(Storage)}")]
[TestGroup("Z02TestGroup")]
[ClassDataSource<CloudStorageEmulator>(Shared = SharedType.PerClass)]
public sealed class CloudStorageHealthCheckTests : HealthCheckTestBase
{
    private readonly CloudStorageEmulator _container;

    public CloudStorageHealthCheckTests(CloudStorageEmulator container) => _container = container;

    [Test]
    public async Task AddCloudStorage_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddCloudStorage("TestContainerHealthy", options =>
                {
                    options.BucketName = CloudStorageEmulator.BucketName;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<StorageClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddCloudStorage_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddCloudStorage("TestContainerDegraded", options =>
                {
                    options.BucketName = CloudStorageEmulator.BucketName;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<StorageClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddCloudStorage_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCloudStorage("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.BucketName = CloudStorageEmulator.BucketName;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<StorageClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddCloudStorage_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCloudStorage("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:GCP:Storage:TestContainerHealthy:BucketName", CloudStorageEmulator.BucketName },
                        { "HealthChecks:GCP:Storage:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<StorageClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddCloudStorage_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCloudStorage("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:GCP:Storage:TestContainerDegraded:BucketName",
                            CloudStorageEmulator.BucketName
                        },
                        { "HealthChecks:GCP:Storage:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<StorageClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddCloudStorage_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCloudStorage("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:GCP:Storage:TestContainerWithKeyedServiceHealthy:BucketName",
                            CloudStorageEmulator.BucketName
                        },
                        { "HealthChecks:GCP:Storage:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:GCP:Storage:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<StorageClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddCloudStorage_UseOptions_WhenBucketDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddCloudStorage("TestContainerWhenBucketDoesNotExistUnhealthy", options =>
                {
                    options.BucketName = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton<StorageClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );
}
