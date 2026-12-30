namespace NetEvolve.HealthChecks.Tests.Integration.OCI.Queue;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Queue;
using Oci.QueueService;

[TestGroup($"{nameof(OCI)}.{nameof(Queue)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class QueueHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public QueueHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCIQueue_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIQueue("TestContainerHealthy", options =>
                {
                    options.QueueId = _container.QueueId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<QueueClient>(_ => _container.CreateClient(x => new QueueClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIQueue_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIQueue("TestContainerDegraded", options =>
                {
                    options.QueueId = _container.QueueId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<QueueClient>(_ => _container.CreateClient(x => new QueueClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIQueue_UseOptions_WithKeyedService_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIQueue("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.QueueId = _container.QueueId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton<QueueClient>("test-key", (_, _) => _container.CreateClient(x => new QueueClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIQueue_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIQueue("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Queue:TestContainerHealthy:QueueId", _container.QueueId },
                        { "HealthChecks:OCI:Queue:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<QueueClient>(_ => _container.CreateClient(x => new QueueClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIQueue_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIQueue("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Queue:TestContainerDegraded:QueueId", _container.QueueId },
                        { "HealthChecks:OCI:Queue:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<QueueClient>(_ => _container.CreateClient(x => new QueueClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIQueue_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIQueue("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Queue:TestContainerWithKeyedServiceHealthy:QueueId", _container.QueueId },
                        { "HealthChecks:OCI:Queue:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:OCI:Queue:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<QueueClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new QueueClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIQueue_UseOptions_WhenQueueDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIQueue("TestContainerWhenQueueDoesNotExistUnhealthy", options =>
                {
                    options.QueueId = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<QueueClient>(_ => _container.CreateClient(x => new QueueClient(x))),
            cancellationToken: cancellationToken
        );
}
