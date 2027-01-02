namespace NetEvolve.HealthChecks.Tests.Unit.Dns;

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Dns;
using TUnit.Mocks;

[TestGroup(nameof(Dns))]
public sealed class DnsHealthCheckTests
{
    private const string TestName = nameof(Dns);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var check = new DnsHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<DnsOptions>.Mock());

        // Act
        async Task Act() => _ = await check.CheckHealthAsync(null!, cancellationToken);

        // Assert
        _ = await Assert.ThrowsAsync<ArgumentNullException>("context", Act);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCancellationTokenIsCancelled_ShouldReturnUnhealthy()
    {
        // Arrange
        var check = new DnsHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<DnsOptions>.Mock());
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var result = await check.CheckHealthAsync(context, new CancellationToken(true));

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Cancellation requested.");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenOptionsAreNull_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var check = new DnsHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<DnsOptions>.Mock());
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var result = await check.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Missing configuration.");
        }
    }

    [Test]
    [Arguments(new string[0], new string[0])]
    [Arguments(new[] { "127.0.0.1" }, new string[0])]
    [Arguments(new[] { "::1", "127.0.0.1" }, new string[0])]
    // Another spelling of the same address is the same address
    [Arguments(new[] { "0:0:0:0:0:0:0:1" }, new string[0])]
    [Arguments(new[] { "192.0.2.1" }, new[] { "192.0.2.1" })]
    [Arguments(new[] { "127.0.0.1", "192.0.2.1", "2001:db8::1" }, new[] { "192.0.2.1", "2001:db8::1" })]
    public async Task FindMissingAddresses_Theory_Expected(string[] expected, string[] missing)
    {
        // Arrange
        IPAddress[] resolved = [IPAddress.Loopback, IPAddress.IPv6Loopback];

        // Act
        var result = DnsHealthCheck.FindMissingAddresses(expected, resolved);

        // Assert
        _ = await Assert.That(result).IsEquivalentTo(missing);
    }
}
