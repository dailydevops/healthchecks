namespace NetEvolve.HealthChecks.Tests.Integration.AWS.CertificateManager;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.CertificateManager;

[TestGroup($"{nameof(AWS)}.{nameof(CertificateManager)}")]
[TestGroup("Z01TestGroup")]
[ClassDataSource<FlociStackInstance>(Shared = SharedType.PerTestSession)]
public class CertificateManagerHealthCheckTests : HealthCheckTestBase
{
    // The emulator answers ResourceNotFoundException for a certificate that was never created.
    private const string UnknownCertificateArn =
        "arn:aws:acm:us-east-1:000000000000:certificate/00000000-0000-0000-0000-000000000000";

    private readonly FlociStackInstance _instance;

    public CertificateManagerHealthCheckTests(FlociStackInstance instance) => _instance = instance;

    [Test]
    public async Task AddAWSCertificateManager_UseOptionsCreate_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSCertificateManager("TestContainerHealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.CertificateArn = _instance.CertificateArn;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSCertificateManager_UseOptionsCreate_WhenUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSCertificateManager("TestContainerUnhealthy", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.CertificateArn = UnknownCertificateArn;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSCertificateManager_UseOptionsCreate_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSCertificateManager("TestContainerDegraded", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.CertificateArn = _instance.CertificateArn;
                    options.Timeout = 0;
                    options.Mode = CreationMode.BasicAuthentication;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSCertificateManager_UseOptionsCreate_WhenExpiresSoon_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAWSCertificateManager("TestContainerExpiresSoon", options =>
                {
                    options.AccessKey = FlociStackInstance.AccessKey;
                    options.SecretKey = FlociStackInstance.SecretKey;
                    options.ServiceUrl = _instance.ConnectionString;
                    options.CertificateArn = _instance.CertificateArn;
                    options.Mode = CreationMode.BasicAuthentication;
                    options.Timeout = 10000;
                    // The certificate of the fixture expires in 2099, which is within this time span.
                    options.ExpiryThreshold = TimeSpan.FromDays(36500);
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    // Configuration-based tests

    [Test]
    public async Task AddAWSCertificateManager_UseConfiguration_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSCertificateManager("TestContainerHealthy"),
            HealthStatus.Healthy,
            config => _ = config.AddInMemoryCollection(CreateValues("TestContainerHealthy", _instance.CertificateArn)),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSCertificateManager_UseConfiguration_WhenUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSCertificateManager("TestContainerUnhealthy"),
            HealthStatus.Unhealthy,
            config => _ = config.AddInMemoryCollection(CreateValues("TestContainerUnhealthy", UnknownCertificateArn)),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAWSCertificateManager_UseConfiguration_WhenExpiresSoon_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAWSCertificateManager("TestContainerExpiresSoon"),
            HealthStatus.Degraded,
            config =>
            {
                var values = CreateValues("TestContainerExpiresSoon", _instance.CertificateArn);
                values["HealthChecks:AWSCertificateManager:TestContainerExpiresSoon:ExpiryThreshold"] =
                    "36500.00:00:00";
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    private Dictionary<string, string?> CreateValues(string name, string certificateArn) =>
        new(StringComparer.Ordinal)
        {
            { $"HealthChecks:AWSCertificateManager:{name}:AccessKey", FlociStackInstance.AccessKey },
            { $"HealthChecks:AWSCertificateManager:{name}:SecretKey", FlociStackInstance.SecretKey },
            { $"HealthChecks:AWSCertificateManager:{name}:ServiceUrl", _instance.ConnectionString },
            { $"HealthChecks:AWSCertificateManager:{name}:CertificateArn", certificateArn },
            { $"HealthChecks:AWSCertificateManager:{name}:Mode", nameof(CreationMode.BasicAuthentication) },
            { $"HealthChecks:AWSCertificateManager:{name}:Timeout", "10000" },
        };
}
