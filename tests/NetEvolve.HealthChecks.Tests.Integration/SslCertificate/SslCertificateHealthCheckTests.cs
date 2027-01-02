namespace NetEvolve.HealthChecks.Tests.Integration.SslCertificate;

using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SslCertificate;

[TestGroup(nameof(SslCertificate))]
[TestGroup("Z03TestGroup")]
[ClassDataSource<TlsEndpoints>(Shared = SharedType.PerClass)]
public class SslCertificateHealthCheckTests : HealthCheckTestBase
{
    private readonly TlsEndpoints _endpoints;

    public SslCertificateHealthCheckTests(TlsEndpoints endpoints) => _endpoints = endpoints;

    [Test]
    public async Task AddSslCertificate_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSslCertificate("TestHealthy", options =>
                {
                    options.Host = "localhost";
                    options.Port = _endpoints.ValidPort;
                    options.ChainPolicy = _endpoints.CreateChainPolicy();
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSslCertificate("TestDegraded", options =>
                {
                    options.Host = "localhost";
                    options.Port = _endpoints.ValidPort;
                    options.ChainPolicy = _endpoints.CreateChainPolicy();
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseOptions_WhenCertificateExpiresSoon_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSslCertificate("TestExpiresSoonDegraded", options =>
                {
                    options.Host = "localhost";
                    options.Port = _endpoints.ValidPort;
                    options.ChainPolicy = _endpoints.CreateChainPolicy();
                    options.ExpiryThreshold = TimeSpan.FromDays(30);
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Degraded,
            // The handshake uses the clock of the system, the comparison with the threshold uses this clock.
            serviceBuilder: services =>
                services.AddSingleton<TimeProvider>(new FixedTimeProvider(TlsEndpoints.ExpiresOn.AddDays(-10))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseOptions_WhenCertificateIsExpired_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSslCertificate("TestExpiredUnhealthy", options =>
                {
                    options.Host = "localhost";
                    options.Port = _endpoints.ExpiredPort;
                    options.ChainPolicy = _endpoints.CreateChainPolicy();
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseOptions_WhenRootIsNotTrusted_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                // Without the policy of the tests, the check uses the trust store of the system.
                _ = healthChecks.AddSslCertificate("TestUntrustedUnhealthy", options =>
                {
                    options.Host = "localhost";
                    options.Port = _endpoints.ValidPort;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseOptions_WhenRevocationCannotBeChecked_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSslCertificate("TestRevocationUnknownUnhealthy", options =>
                {
                    options.Host = "localhost";
                    options.Port = _endpoints.ValidPort;
                    options.ChainPolicy = _endpoints.CreateChainPolicy(X509RevocationMode.Online);
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseOptions_WhenHostDoesNotMatch_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                // The certificate is issued for `localhost`, not for the address.
                _ = healthChecks.AddSslCertificate("TestNameMismatchUnhealthy", options =>
                {
                    options.Host = "127.0.0.1";
                    options.Port = _endpoints.ValidPort;
                    options.ChainPolicy = _endpoints.CreateChainPolicy();
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseOptions_WhenPortIsClosed_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddSslCertificate("TestClosedPortUnhealthy", options =>
                {
                    options.Host = "127.0.0.1";
                    options.Port = _endpoints.ClosedPort;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            // The port is different in every run.
            clearJToken: token =>
                token is null
                    ? null
                    : Argon.JToken.Parse(
                        token.ToString().Replace($":{_endpoints.ClosedPort}`", ":<port>`", StringComparison.Ordinal)
                    ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSslCertificate("TestHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:SslCertificate:TestHealthy:Host", "localhost" },
                    { "HealthChecks:SslCertificate:TestHealthy:Port", $"{_endpoints.ValidPort}" },
                    { "HealthChecks:SslCertificate:TestHealthy:ExpiryThreshold", "30.00:00:00" },
                    { "HealthChecks:SslCertificate:TestHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services =>
                services.Configure<SslCertificateOptions>("TestHealthy", options =>
                    options.ChainPolicy = _endpoints.CreateChainPolicy()
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSslCertificate("TestDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:SslCertificate:TestDegraded:Host", "localhost" },
                    { "HealthChecks:SslCertificate:TestDegraded:Port", $"{_endpoints.ValidPort}" },
                    { "HealthChecks:SslCertificate:TestDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            serviceBuilder: services =>
                services.Configure<SslCertificateOptions>("TestDegraded", options =>
                    options.ChainPolicy = _endpoints.CreateChainPolicy()
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseConfiguration_HostEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSslCertificate("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:SslCertificate:TestNoValues:Host", "" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSslCertificate_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSslCertificate("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:SslCertificate:TestNoValues:Host", "localhost" },
                    { "HealthChecks:SslCertificate:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
