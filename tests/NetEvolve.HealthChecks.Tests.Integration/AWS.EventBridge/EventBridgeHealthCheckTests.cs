namespace NetEvolve.HealthChecks.Tests.Integration.AWS.EventBridge;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.EventBridge;

[TestGroup($"{nameof(AWS)}.{nameof(EventBridge)}")]
[TestGroup("Z01TestGroup")]
[ClassDataSource<FlociStackInstance>(Shared = SharedType.PerTestSession)]
public class EventBridgeHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociStackInstance _instance;

    public EventBridgeHealthCheckTests(FlociStackInstance instance) => _instance = instance;

    [Test]
    public async Task AddAWSEventBridge_UseOptionsCreate_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSEventBridge("TestContainerHealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.EventBusName = FlociStackInstance.EventBusName;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSEventBridge_UseOptionsCreate_WhenUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSEventBridge("TestContainerUnhealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.EventBusName = "unknown-bus";
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSEventBridge_UseOptionsCreate_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSEventBridge("TestContainerDegraded", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.EventBusName = FlociStackInstance.EventBusName;
                    options.Timeout = 0;
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    // Configuration-based tests

    [Test]
    public async Task AddAWSEventBridge_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSEventBridge("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSEventBridge:TestContainerHealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSEventBridge:TestContainerHealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSEventBridge:TestContainerHealthy:ServiceUrl", _instance.ConnectionString },
                    {
                        "HealthChecks:AWSEventBridge:TestContainerHealthy:EventBusName",
                        FlociStackInstance.EventBusName
                    },
                    {
                        "HealthChecks:AWSEventBridge:TestContainerHealthy:Mode",
                        nameof(CreationMode.BasicAuthentication)
                    },
                    { "HealthChecks:AWSEventBridge:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSEventBridge_UseConfiguration_WhenUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSEventBridge("TestContainerUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSEventBridge:TestContainerUnhealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSEventBridge:TestContainerUnhealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSEventBridge:TestContainerUnhealthy:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSEventBridge:TestContainerUnhealthy:EventBusName", "unknown-bus" },
                    {
                        "HealthChecks:AWSEventBridge:TestContainerUnhealthy:Mode",
                        nameof(CreationMode.BasicAuthentication)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSEventBridge_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSEventBridge("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSEventBridge:TestContainerDegraded:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSEventBridge:TestContainerDegraded:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSEventBridge:TestContainerDegraded:ServiceUrl", _instance.ConnectionString },
                    {
                        "HealthChecks:AWSEventBridge:TestContainerDegraded:EventBusName",
                        FlociStackInstance.EventBusName
                    },
                    { "HealthChecks:AWSEventBridge:TestContainerDegraded:Timeout", "0" },
                    {
                        "HealthChecks:AWSEventBridge:TestContainerDegraded:Mode",
                        nameof(CreationMode.BasicAuthentication)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
