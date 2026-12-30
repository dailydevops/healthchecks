namespace NetEvolve.HealthChecks.Tests.Integration.Smtp;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Smtp;

[TestGroup(nameof(Smtp))]
[TestGroup("Z05TestGroup")]
[ClassDataSource<SmtpServer>(Shared = SharedType.PerClass)]
public sealed class SmtpHealthCheckTests : HealthCheckTestBase
{
    private readonly SmtpServer _container;

    public SmtpHealthCheckTests(SmtpServer container) => _container = container;

    [Test]
    public async Task AddSmtp_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSmtp("TestContainerHealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.SecureSocketOptions = SecureSocketOptions.None;
                    options.Username = SmtpServer.Username;
                    options.Password = SmtpServer.Password;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSmtp_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSmtp("TestContainerDegraded", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.SecureSocketOptions = SecureSocketOptions.None;
                    options.Username = SmtpServer.Username;
                    options.Password = SmtpServer.Password;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSmtp_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSmtp("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Smtp:TestContainerHealthy:Host", _container.Host },
                        {
                            "HealthChecks:Smtp:TestContainerHealthy:Port",
                            _container.Port.ToString(CultureInfo.InvariantCulture)
                        },
                        {
                            "HealthChecks:Smtp:TestContainerHealthy:SecureSocketOptions",
                            nameof(SecureSocketOptions.None)
                        },
                        { "HealthChecks:Smtp:TestContainerHealthy:Username", SmtpServer.Username },
                        { "HealthChecks:Smtp:TestContainerHealthy:Password", SmtpServer.Password },
                        { "HealthChecks:Smtp:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSmtp_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSmtp("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Smtp:TestContainerDegraded:Host", _container.Host },
                        {
                            "HealthChecks:Smtp:TestContainerDegraded:Port",
                            _container.Port.ToString(CultureInfo.InvariantCulture)
                        },
                        {
                            "HealthChecks:Smtp:TestContainerDegraded:SecureSocketOptions",
                            nameof(SecureSocketOptions.None)
                        },
                        { "HealthChecks:Smtp:TestContainerDegraded:Username", SmtpServer.Username },
                        { "HealthChecks:Smtp:TestContainerDegraded:Password", SmtpServer.Password },
                        { "HealthChecks:Smtp:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSmtp_UseOptions_WithoutCredentials_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSmtp("TestContainerWithoutCredentialsHealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.SecureSocketOptions = SecureSocketOptions.None;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSmtp_UseOptions_WhenPasswordInvalid_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSmtp("TestContainerWhenPasswordInvalidUnhealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.SecureSocketOptions = SecureSocketOptions.None;
                    options.Username = SmtpServer.Username;
                    options.Password = "invalid";
                    options.Timeout = 10000;
                }), HealthStatus.Unhealthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSmtp_UseOptions_WhenTlsNotSupported_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSmtp("TestContainerWhenTlsNotSupportedUnhealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.SecureSocketOptions = SecureSocketOptions.StartTls;
                    options.Username = SmtpServer.Username;
                    options.Password = SmtpServer.Password;
                    options.Timeout = 10000;
                }), HealthStatus.Unhealthy, cancellationToken: cancellationToken);
}
