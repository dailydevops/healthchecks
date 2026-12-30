namespace NetEvolve.HealthChecks.Tests.Integration.OCI.Notifications;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Notifications;
using Oci.OnsService;

[TestGroup($"{nameof(OCI)}.{nameof(Notifications)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class NotificationsHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public NotificationsHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCINotifications_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCINotifications("TestContainerHealthy", options =>
                {
                    options.TopicId = _container.TopicId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<NotificationControlPlaneClient>(_ => _container.CreateClient(x => new NotificationControlPlaneClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCINotifications_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCINotifications("TestContainerDegraded", options =>
                {
                    options.TopicId = _container.TopicId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<NotificationControlPlaneClient>(_ => _container.CreateClient(x => new NotificationControlPlaneClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCINotifications_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINotifications("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.TopicId = _container.TopicId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<NotificationControlPlaneClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new NotificationControlPlaneClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCINotifications_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINotifications("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Notifications:TestContainerHealthy:TopicId", _container.TopicId },
                        { "HealthChecks:OCI:Notifications:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<NotificationControlPlaneClient>(_ =>
                    _container.CreateClient(x => new NotificationControlPlaneClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCINotifications_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINotifications("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Notifications:TestContainerDegraded:TopicId", _container.TopicId },
                        { "HealthChecks:OCI:Notifications:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<NotificationControlPlaneClient>(_ =>
                    _container.CreateClient(x => new NotificationControlPlaneClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCINotifications_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINotifications("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:Notifications:TestContainerWithKeyedServiceHealthy:TopicId",
                            _container.TopicId
                        },
                        { "HealthChecks:OCI:Notifications:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        {
                            "HealthChecks:OCI:Notifications:TestContainerWithKeyedServiceHealthy:KeyedService",
                            "test-key"
                        },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<NotificationControlPlaneClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new NotificationControlPlaneClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCINotifications_UseOptions_WhenTopicDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINotifications("TestContainerWhenTopicDoesNotExistUnhealthy", options =>
                {
                    options.TopicId = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<NotificationControlPlaneClient>(_ =>
                    _container.CreateClient(x => new NotificationControlPlaneClient(x))
                ),
            cancellationToken: cancellationToken
        );
}
