namespace NetEvolve.HealthChecks.Tests.Integration.AWS.SNS;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.SNS;

[TestGroup($"{nameof(AWS)}.{nameof(SNS)}")]
[TestGroup("Z01TestGroup")]
[ClassDataSource<FlociStackInstance>(Shared = SharedType.PerTestSession)]
public class SimpleNotificationServiceHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociStackInstance _instance;

    public SimpleNotificationServiceHealthCheckTests(FlociStackInstance instance) => _instance = instance;

    [Test]
    public async Task AddSimpleNotificationService_UseOptionsCreate_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSimpleNotificationService("TestContainerHealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.TopicName = FlociStackInstance.TopicName;
                    options.Subscription = _instance.Subscription;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSimpleNotificationService_UseOptionsCreate_WhenSubscriptionInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSimpleNotificationService("TestContainerUnhealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.TopicName = FlociStackInstance.TopicName;
                    options.Subscription = "NotFound";
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSimpleNotificationService_UseOptionsCreate_WhenTopicInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSimpleNotificationService("TestContainerUnhealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.TopicName = "Invalid";
                    options.Subscription = _instance.Subscription;
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSimpleNotificationService_UseOptionsCreate_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSimpleNotificationService("TestContainerDegraded", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.TopicName = FlociStackInstance.TopicName;
                    options.Subscription = _instance.Subscription;
                    options.Timeout = 0;
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSimpleNotificationService_Run101Subscriptions_Healthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string topicName = "MassOf101Subscriptions";
        await using var subcription = await _instance.CreateNumberOfSubscriptions(topicName, 101, cancellationToken);

        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSimpleNotificationService("TestContainerHealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.TopicName = topicName;
                    options.Subscription = subcription.SubscriptionArn;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 60000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );
    }

    // Configuration-based tests

    [Test]
    public async Task AddSimpleNotificationService_UseConfiguration_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSimpleNotificationService("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSSNS:TestContainerHealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSSNS:TestContainerHealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSSNS:TestContainerHealthy:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSSNS:TestContainerHealthy:TopicName", FlociStackInstance.TopicName },
                    { "HealthChecks:AWSSNS:TestContainerHealthy:Subscription", _instance.Subscription },
                    { "HealthChecks:AWSSNS:TestContainerHealthy:Mode", nameof(CreationMode.BasicAuthentication) },
                    { "HealthChecks:AWSSNS:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSimpleNotificationService_UseConfiguration_WhenSubscriptionInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSimpleNotificationService("TestContainerUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:TopicName", FlociStackInstance.TopicName },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:Subscription", "NotFound" },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:Mode", nameof(CreationMode.BasicAuthentication) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSimpleNotificationService_UseConfiguration_WhenTopicInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSimpleNotificationService("TestContainerUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:TopicName", "Invalid" },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:Subscription", _instance.Subscription },
                    { "HealthChecks:AWSSNS:TestContainerUnhealthy:Mode", nameof(CreationMode.BasicAuthentication) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSimpleNotificationService_UseConfiguration_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSimpleNotificationService("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSSNS:TestContainerDegraded:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSSNS:TestContainerDegraded:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSSNS:TestContainerDegraded:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSSNS:TestContainerDegraded:TopicName", FlociStackInstance.TopicName },
                    { "HealthChecks:AWSSNS:TestContainerDegraded:Subscription", _instance.Subscription },
                    { "HealthChecks:AWSSNS:TestContainerDegraded:Timeout", "0" },
                    { "HealthChecks:AWSSNS:TestContainerDegraded:Mode", nameof(CreationMode.BasicAuthentication) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSimpleNotificationService_UseConfiguration_Run101Subscriptions_Healthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string topicName = "MassOf101SubscriptionsConfig";
        await using (var subscription = await _instance.CreateNumberOfSubscriptions(topicName, 101, cancellationToken))
        {
            await RunAndVerify(
                healthChecks => healthChecks.AddSimpleNotificationService("TestContainerHealthy"),
                HealthStatus.Healthy,
                config =>
                {
                    var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:AWSSNS:TestContainerHealthy:AccessKey", FlociStackInstance.AccessKey },
                        { "HealthChecks:AWSSNS:TestContainerHealthy:SecretKey", FlociStackInstance.SecretKey },
                        { "HealthChecks:AWSSNS:TestContainerHealthy:ServiceUrl", _instance.ConnectionString },
                        { "HealthChecks:AWSSNS:TestContainerHealthy:TopicName", topicName },
                        { "HealthChecks:AWSSNS:TestContainerHealthy:Subscription", subscription.SubscriptionArn },
                        { "HealthChecks:AWSSNS:TestContainerHealthy:Mode", nameof(CreationMode.BasicAuthentication) },
                        { "HealthChecks:AWSSNS:TestContainerHealthy:Timeout", "60000" }, // Set a reasonable timeout
                    };
                    _ = config.AddInMemoryCollection(values);
                },
                cancellationToken: cancellationToken
            );
        }
    }

    [Test]
    public async Task AddSimpleNotificationService_WhenTopicIsDeleted_ShouldBecomeUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        const string topicName = "DeletedLater";
        var subscription = "";
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddHealthChecks()
            .AddSimpleNotificationService("TestContainer", options =>
            {
                options.AccessKey = FlociStackInstance.AccessKey;
                options.SecretKey = FlociStackInstance.SecretKey;
                options.ServiceUrl = _instance.ConnectionString;
                options.TopicName = topicName;
                options.Subscription = subscription;
                options.Mode = CreationMode.BasicAuthentication;
                options.Timeout = 10000;
            });
        await using var provider = services.BuildServiceProvider();
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        HealthReport first;
        HealthReport second;
        await using (var created = await _instance.CreateNumberOfSubscriptions(topicName, 1, cancellationToken))
        {
            subscription = created.SubscriptionArn;
            first = await service.CheckHealthAsync(cancellationToken);
            second = await service.CheckHealthAsync(cancellationToken);
        }

        var deleted = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(first.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(second.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(deleted.Status).IsEqualTo(HealthStatus.Unhealthy);
        }
    }
}
