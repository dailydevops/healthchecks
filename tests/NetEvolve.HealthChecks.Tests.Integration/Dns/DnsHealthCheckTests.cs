namespace NetEvolve.HealthChecks.Tests.Integration.Dns;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Dns;

[TestGroup(nameof(Dns))]
[TestGroup("Z03TestGroup")]
public class DnsHealthCheckTests : HealthCheckTestBase
{
    // The top-level domain `invalid` is reserved, a name below it never resolves.
    private const string UnknownHostName = "does-not-exist.invalid";

    // An address of the range that is reserved for documentation.
    private const string UnexpectedAddress = "192.0.2.1";

    [Test]
    public async Task AddDns_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDns("TestHealthy", options =>
                {
                    options.HostName = "localhost";
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseOptions_WithExpectedAddress_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDns("TestExpectedAddressHealthy", options =>
                {
                    options.HostName = "localhost";
                    options.ExpectedAddresses.Add("127.0.0.1");
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDns("TestDegraded", options =>
                {
                    options.HostName = "localhost";
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseOptions_WhenAddressIsNotExpected_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDns("TestUnexpectedAddressUnhealthy", options =>
                {
                    options.HostName = "localhost";
                    options.ExpectedAddresses.Add(UnexpectedAddress);
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseOptions_WhenHostNameIsUnknown_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDns("TestUnknownUnhealthy", options =>
                {
                    options.HostName = UnknownHostName;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Unhealthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDns("TestHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Dns:TestHealthy:HostName", "localhost" },
                    { "HealthChecks:Dns:TestHealthy:ExpectedAddresses:0", "127.0.0.1" },
                    { "HealthChecks:Dns:TestHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDns("TestDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Dns:TestDegraded:HostName", "localhost" },
                    { "HealthChecks:Dns:TestDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseConfiguration_WhenAddressIsNotExpected_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDns("TestUnexpectedAddressUnhealthy"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Dns:TestUnexpectedAddressUnhealthy:HostName", "localhost" },
                    { "HealthChecks:Dns:TestUnexpectedAddressUnhealthy:ExpectedAddresses:0", UnexpectedAddress },
                    { "HealthChecks:Dns:TestUnexpectedAddressUnhealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseConfiguration_HostNameEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDns("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?> { { "HealthChecks:Dns:TestNoValues:HostName", "" } };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDns_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddDns("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:Dns:TestNoValues:HostName", "localhost" },
                    { "HealthChecks:Dns:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
