namespace NetEvolve.HealthChecks.Tests.Integration.Sftp;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Sftp;
using Testcontainers.Sftp;

[TestGroup(nameof(Sftp))]
[TestGroup("Z05TestGroup")]
[ClassDataSource<SftpServer>(Shared = SharedType.PerClass)]
public sealed class SftpHealthCheckTests : HealthCheckTestBase
{
    private readonly SftpServer _container;

    public SftpHealthCheckTests(SftpServer container) => _container = container;

    [Test]
    public async Task AddSftp_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSftp("TestContainerHealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.HostKeyFingerprint = _container.HostKeyFingerprint;
                    options.Username = SftpServer.Username;
                    options.Password = SftpServer.Password;
                    options.Path = "/upload";
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSftp_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSftp("TestContainerDegraded", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.HostKeyFingerprint = _container.HostKeyFingerprint;
                    options.Username = SftpServer.Username;
                    options.Password = SftpServer.Password;
                    options.Path = "/upload";
                    options.Timeout = 0;
                }), HealthStatus.Degraded, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSftp_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSftp("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Sftp:TestContainerHealthy:Host", _container.Host },
                        {
                            "HealthChecks:Sftp:TestContainerHealthy:Port",
                            _container.Port.ToString(CultureInfo.InvariantCulture)
                        },
                        { "HealthChecks:Sftp:TestContainerHealthy:HostKeyFingerprint", _container.HostKeyFingerprint },
                        { "HealthChecks:Sftp:TestContainerHealthy:Username", SftpServer.Username },
                        { "HealthChecks:Sftp:TestContainerHealthy:Password", SftpServer.Password },
                        { "HealthChecks:Sftp:TestContainerHealthy:Path", "/upload" },
                        { "HealthChecks:Sftp:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSftp_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSftp("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:Sftp:TestContainerDegraded:Host", _container.Host },
                        {
                            "HealthChecks:Sftp:TestContainerDegraded:Port",
                            _container.Port.ToString(CultureInfo.InvariantCulture)
                        },
                        { "HealthChecks:Sftp:TestContainerDegraded:HostKeyFingerprint", _container.HostKeyFingerprint },
                        { "HealthChecks:Sftp:TestContainerDegraded:Username", SftpServer.Username },
                        { "HealthChecks:Sftp:TestContainerDegraded:Password", SftpServer.Password },
                        { "HealthChecks:Sftp:TestContainerDegraded:Path", "/upload" },
                        { "HealthChecks:Sftp:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSftp_UseOptions_WithPrivateKey_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSftp("TestContainerWithPrivateKeyHealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.HostKeyFingerprint = _container.HostKeyFingerprint;
                    options.Username = SftpServer.Username;
                    options.Path = "/upload";
                    options.Timeout = 10000;
                    options.PrivateKeyPath = _container.PrivateKeyPath;
                }), HealthStatus.Healthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSftp_UseOptions_WithUntrustedHostKeyAllowed_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSftp("TestContainerWithUntrustedHostKeyAllowedHealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.Username = SftpServer.Username;
                    options.Password = SftpServer.Password;
                    options.Path = "/upload";
                    options.Timeout = 10000;
                    options.AllowUntrustedHostKey = true;
                }),
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSftp_UseOptions_WhenHostKeyDoesNotMatch_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSftp("TestContainerWhenHostKeyDoesNotMatchUnhealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.HostKeyFingerprint = "SHA256:invalid";
                    options.Username = SftpServer.Username;
                    options.Password = SftpServer.Password;
                    options.Path = "/upload";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSftp_UseOptions_WhenPasswordInvalid_Unhealthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSftp("TestContainerWhenPasswordInvalidUnhealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.HostKeyFingerprint = _container.HostKeyFingerprint;
                    options.Username = SftpServer.Username;
                    options.Password = "invalid";
                    options.Path = "/upload";
                    options.Timeout = 10000;
                }), HealthStatus.Unhealthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSftp_UseOptions_WhenPathDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(healthChecks => healthChecks.AddSftp("TestContainerWhenPathDoesNotExistUnhealthy", options =>
                {
                    options.Host = _container.Host;
                    options.Port = _container.Port;
                    options.HostKeyFingerprint = _container.HostKeyFingerprint;
                    options.Username = SftpServer.Username;
                    options.Password = SftpServer.Password;
                    options.Path = "/invalid";
                    options.Timeout = 10000;
                }), HealthStatus.Unhealthy, cancellationToken: cancellationToken);

    [Test]
    public async Task AddSftp_UseOptions_WhenSubsystemNeverAnswers_Unhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The server accepts the login, but its SFTP subsystem is a process that stays silent.
        await using var container = new SftpBuilder(
            /*dockerimage*/"atmoz/sftp:alpine"
        )
            .WithLogger(NullLogger.Instance)
            .WithResourceMapping(
                Encoding.UTF8.GetBytes(
                    "HostKey /etc/ssh/ssh_host_ed25519_key\nPasswordAuthentication yes\nSubsystem sftp /bin/sleep 600\n"
                ),
                "/etc/ssh/sshd_config"
            )
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Server listening on"))
            .Build();
        await container.StartAsync(cancellationToken);

        // The check gives up after 30 seconds without an answer. Task.Run, because the probe blocks the calling thread.
        await Task.Run(
                async () =>
                    await RunAndVerify(
                        healthChecks =>
                            healthChecks.AddSftp("TestContainerWhenSubsystemNeverAnswersUnhealthy", options =>
                            {
                                options.Host = container.Hostname;
                                options.Port = container.GetMappedPublicPort(SftpBuilder.SftpPort);
                                options.AllowUntrustedHostKey = true;
                                options.Username = SftpServer.Username;
                                options.Password = SftpServer.Password;
                            }),
                        HealthStatus.Unhealthy,
                        cancellationToken: cancellationToken
                    ),
                cancellationToken
            )
            .WaitAsync(TimeSpan.FromSeconds(60), cancellationToken);
    }
}
