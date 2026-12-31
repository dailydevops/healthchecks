namespace NetEvolve.HealthChecks.Tests.Integration.IbmMQ;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IBM.WMQ;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.IbmMQ;

[TestGroup(nameof(IbmMQ))]
[TestGroup("Z00TestGroup")]
[ClassDataSource<IbmMQContainer>(Shared = SharedType.PerClass)]
public sealed class IbmMQHealthCheckTests : HealthCheckTestBase
{
    private readonly IbmMQContainer _container;

    public IbmMQHealthCheckTests(IbmMQContainer container) => _container = container;

    [Test]
    public async Task AddIbmMQ_UseOptions_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var queueManager = CreateQueueManager(_container.Host);

        await RunAndVerify(
            healthChecks => healthChecks.AddIbmMQ("TestContainerHealthy", options => options.Timeout = 10000),
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(queueManager),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddIbmMQ_UseOptions_AndDisconnected_Unhealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var queueManager = CreateQueueManager(_container.Host);

        queueManager.Disconnect();

        await RunAndVerify(
            healthChecks => healthChecks.AddIbmMQ("TestContainerHealthy", options => options.Timeout = 10000),
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton(queueManager),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddIbmMQ_WhenQueueManagerStopsAnswering_Unhealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The shared container must not be paused.
        await using var container = new IbmMQContainer();
        await container.InitializeAsync();
        using var queueManager = CreateQueueManager(container.Host);
        await using var provider = CreateProvider(queueManager, "Test");
        var service = provider.GetRequiredService<HealthCheckService>();

        var before = await service.CheckHealthAsync(cancellationToken);
        await container.PauseAsync(cancellationToken);
        var after = await service.CheckHealthAsync(cancellationToken);
        // The client can only disconnect if the queue manager answers.
        await container.UnpauseAsync(cancellationToken);

        using (Assert.Multiple())
        {
            _ = await Assert.That(before.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(after.Status).IsEqualTo(HealthStatus.Unhealthy);
            // The own limit and the general one end at the same time, so either of them may report the failure.
        }
    }

    [Test]
    public async Task AddIbmMQ_WhenChecksShareQueueManager_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var queueManager = CreateQueueManager(_container.Host);
        await using var provider = CreateProvider(queueManager, [.. Enumerable.Range(0, 20).Select(i => $"Test{i}")]);
        var service = provider.GetRequiredService<HealthCheckService>();

        var report = await service.CheckHealthAsync(cancellationToken);

        _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
    }

    [Test]
    public async Task AddIbmMQ_UseOptionsWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var queueManager = CreateQueueManager(_container.Host);

        await RunAndVerify(healthChecks => healthChecks.AddIbmMQ("TestContainerKeyedHealthy", options =>
                {
                    options.KeyedService = "ibmmq-test";
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton("ibmmq-test", (_, _) => queueManager), cancellationToken: cancellationToken);
    }

    [Test]
    public async Task AddIbmMQ_UseOptions_Degraded(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var queueManager = CreateQueueManager(_container.Host);

        await RunAndVerify(
            healthChecks => healthChecks.AddIbmMQ("TestContainerDegraded", options => options.Timeout = 0),
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(queueManager),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddIbmMQ_UseConfiguration_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var queueManager = CreateQueueManager(_container.Host);

        await RunAndVerify(
            healthChecks => healthChecks.AddIbmMQ("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:IbmMQ:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(queueManager),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddIbmMQ_UseConfigurationWithKeyedService_Healthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var queueManager = CreateQueueManager(_container.Host);

        await RunAndVerify(
            healthChecks => healthChecks.AddIbmMQ("TestContainerKeyedHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:IbmMQ:TestContainerKeyedHealthy:KeyedService", "ibmmq-test-config" },
                    { "HealthChecks:IbmMQ:TestContainerKeyedHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddKeyedSingleton("ibmmq-test-config", (_, _) => queueManager),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddIbmMQ_UseConfiguration_Degraded(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var queueManager = CreateQueueManager(_container.Host);

        await RunAndVerify(
            healthChecks => healthChecks.AddIbmMQ("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:IbmMQ:TestContainerDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services => services.AddSingleton(queueManager),
            cancellationToken: cancellationToken
        );
    }

    private static ServiceProvider CreateProvider(MQQueueManager queueManager, params string[] names)
    {
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(queueManager);
        var healthChecks = services.AddHealthChecks();
        foreach (var name in names)
        {
            _ = healthChecks.AddIbmMQ(name, options => options.Timeout = 10000);
        }

        return services.BuildServiceProvider();
    }

    private static MQQueueManager CreateQueueManager(string host)
    {
        var properties = new Hashtable
        {
            { MQC.TRANSPORT_PROPERTY, MQC.TRANSPORT_MQSERIES_MANAGED },
            { MQC.CHANNEL_PROPERTY, IbmMQContainer.Channel },
            { MQC.CONNECTION_NAME_PROPERTY, host },
            { MQC.USER_ID_PROPERTY, IbmMQContainer.User },
            { MQC.PASSWORD_PROPERTY, IbmMQContainer.Password },
        };

        return new MQQueueManager(IbmMQContainer.QueueManager, properties);
    }
}
