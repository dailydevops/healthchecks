namespace NetEvolve.HealthChecks.Tests.Integration.AWS.SystemsManager;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.SystemsManager;

[TestGroup($"{nameof(AWS)}.{nameof(SystemsManager)}")]
[TestGroup("Z01TestGroup")]
[ClassDataSource<FlociStackInstance>(Shared = SharedType.PerTestSession)]
public class SystemsManagerHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociStackInstance _instance;

    public SystemsManagerHealthCheckTests(FlociStackInstance instance) => _instance = instance;

    [Test]
    public async Task AddAWSSystemsManager_UseOptionsCreate_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSSystemsManager("TestContainerHealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.ParameterName = FlociStackInstance.ParameterName;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSSystemsManager_UseOptionsCreate_WhenParameterInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSSystemsManager("TestContainerUnhealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.ParameterName = "invalid";
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSSystemsManager_UseOptionsCreate_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSSystemsManager("TestContainerDegraded", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.ParameterName = FlociStackInstance.ParameterName;
                    options.Timeout = 0;
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    // Configuration-based tests

    [Test]
    public async Task AddAWSSystemsManager_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSSystemsManager("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSSystemsManager:TestContainerHealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSSystemsManager:TestContainerHealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSSystemsManager:TestContainerHealthy:ServiceUrl", _instance.ConnectionString },
                    {
                        "HealthChecks:AWSSystemsManager:TestContainerHealthy:ParameterName",
                        FlociStackInstance.ParameterName
                    },
                    {
                        "HealthChecks:AWSSystemsManager:TestContainerHealthy:Mode",
                        nameof(CreationMode.BasicAuthentication)
                    },
                    { "HealthChecks:AWSSystemsManager:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSSystemsManager_UseConfiguration_WhenParameterInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSSystemsManager("TestContainerUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSSystemsManager:TestContainerUnhealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSSystemsManager:TestContainerUnhealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSSystemsManager:TestContainerUnhealthy:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSSystemsManager:TestContainerUnhealthy:ParameterName", "invalid" },
                    {
                        "HealthChecks:AWSSystemsManager:TestContainerUnhealthy:Mode",
                        nameof(CreationMode.BasicAuthentication)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSSystemsManager_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSSystemsManager("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSSystemsManager:TestContainerDegraded:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSSystemsManager:TestContainerDegraded:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSSystemsManager:TestContainerDegraded:ServiceUrl", _instance.ConnectionString },
                    {
                        "HealthChecks:AWSSystemsManager:TestContainerDegraded:ParameterName",
                        FlociStackInstance.ParameterName
                    },
                    { "HealthChecks:AWSSystemsManager:TestContainerDegraded:Timeout", "0" },
                    {
                        "HealthChecks:AWSSystemsManager:TestContainerDegraded:Mode",
                        nameof(CreationMode.BasicAuthentication)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
