namespace NetEvolve.HealthChecks.Tests.Integration.OCI.ObjectStorage;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.ObjectStorage;
using Oci.ObjectstorageService;

[TestGroup($"{nameof(OCI)}.{nameof(ObjectStorage)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class ObjectStorageHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public ObjectStorageHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCIObjectStorage_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIObjectStorage("TestContainerHealthy", options =>
                {
                    options.NamespaceName = _container.NamespaceName;
                    options.BucketName = FlociOciInstance.BucketName;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<ObjectStorageClient>(_ => _container.CreateClient(x => new ObjectStorageClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIObjectStorage_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIObjectStorage("TestContainerDegraded", options =>
                {
                    options.NamespaceName = _container.NamespaceName;
                    options.BucketName = FlociOciInstance.BucketName;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<ObjectStorageClient>(_ => _container.CreateClient(x => new ObjectStorageClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIObjectStorage_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIObjectStorage("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.NamespaceName = _container.NamespaceName;
                    options.BucketName = FlociOciInstance.BucketName;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<ObjectStorageClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new ObjectStorageClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIObjectStorage_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIObjectStorage("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:ObjectStorage:TestContainerHealthy:NamespaceName",
                            _container.NamespaceName
                        },
                        {
                            "HealthChecks:OCI:ObjectStorage:TestContainerHealthy:BucketName",
                            FlociOciInstance.BucketName
                        },
                        { "HealthChecks:OCI:ObjectStorage:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<ObjectStorageClient>(_ =>
                    _container.CreateClient(x => new ObjectStorageClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIObjectStorage_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIObjectStorage("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:ObjectStorage:TestContainerDegraded:NamespaceName",
                            _container.NamespaceName
                        },
                        {
                            "HealthChecks:OCI:ObjectStorage:TestContainerDegraded:BucketName",
                            FlociOciInstance.BucketName
                        },
                        { "HealthChecks:OCI:ObjectStorage:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<ObjectStorageClient>(_ =>
                    _container.CreateClient(x => new ObjectStorageClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIObjectStorage_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIObjectStorage("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:ObjectStorage:TestContainerWithKeyedServiceHealthy:NamespaceName",
                            _container.NamespaceName
                        },
                        {
                            "HealthChecks:OCI:ObjectStorage:TestContainerWithKeyedServiceHealthy:BucketName",
                            FlociOciInstance.BucketName
                        },
                        { "HealthChecks:OCI:ObjectStorage:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:OCI:ObjectStorage:TestContainerWithKeyedServiceHealthy:KeyedService",
                            "test-key"
                        },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<ObjectStorageClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new ObjectStorageClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIObjectStorage_UseOptions_WhenBucketDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIObjectStorage("TestContainerWhenBucketDoesNotExistUnhealthy", options =>
                {
                    options.NamespaceName = _container.NamespaceName;
                    options.BucketName = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<ObjectStorageClient>(_ =>
                    _container.CreateClient(x => new ObjectStorageClient(x))
                ),
            cancellationToken: cancellationToken
        );
}
