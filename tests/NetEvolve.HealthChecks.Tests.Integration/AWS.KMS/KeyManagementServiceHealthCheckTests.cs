namespace NetEvolve.HealthChecks.Tests.Integration.AWS.KMS;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.KMS;

[TestGroup($"{nameof(AWS)}.{nameof(KMS)}")]
[TestGroup("Z01TestGroup")]
[ClassDataSource<FlociStackInstance>(Shared = SharedType.PerTestSession)]
public class KeyManagementServiceHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociStackInstance _instance;

    public KeyManagementServiceHealthCheckTests(FlociStackInstance instance) => _instance = instance;

    [Test]
    public async Task AddAWSKMS_UseOptionsCreate_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSKMS("TestContainerHealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.KeyId = FlociStackInstance.KeyAlias;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSKMS_UseOptionsCreate_WhenKeyInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSKMS("TestContainerUnhealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.KeyId = "invalid";
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSKMS_UseOptionsCreate_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSKMS("TestContainerDegraded", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.KeyId = FlociStackInstance.KeyAlias;
                    options.Timeout = 0;
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSKMS_UseOptionsCreate_WhenKeyDisabled_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSKMS("TestContainerUnhealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.KeyId = FlociStackInstance.DisabledKeyAlias;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    // Configuration-based tests

    [Test]
    public async Task AddAWSKMS_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSKMS("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSKMS:TestContainerHealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSKMS:TestContainerHealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSKMS:TestContainerHealthy:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSKMS:TestContainerHealthy:KeyId", FlociStackInstance.KeyAlias },
                    { "HealthChecks:AWSKMS:TestContainerHealthy:Mode", nameof(CreationMode.BasicAuthentication) },
                    { "HealthChecks:AWSKMS:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSKMS_UseConfiguration_WhenKeyInvalid_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSKMS("TestContainerUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSKMS:TestContainerUnhealthy:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSKMS:TestContainerUnhealthy:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSKMS:TestContainerUnhealthy:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSKMS:TestContainerUnhealthy:KeyId", "invalid" },
                    { "HealthChecks:AWSKMS:TestContainerUnhealthy:Mode", nameof(CreationMode.BasicAuthentication) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSKMS_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSKMS("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AWSKMS:TestContainerDegraded:AccessKey", FlociStackInstance.AccessKey },
                    { "HealthChecks:AWSKMS:TestContainerDegraded:SecretKey", FlociStackInstance.SecretKey },
                    { "HealthChecks:AWSKMS:TestContainerDegraded:ServiceUrl", _instance.ConnectionString },
                    { "HealthChecks:AWSKMS:TestContainerDegraded:KeyId", FlociStackInstance.KeyAlias },
                    { "HealthChecks:AWSKMS:TestContainerDegraded:Timeout", "0" },
                    { "HealthChecks:AWSKMS:TestContainerDegraded:Mode", nameof(CreationMode.BasicAuthentication) },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
