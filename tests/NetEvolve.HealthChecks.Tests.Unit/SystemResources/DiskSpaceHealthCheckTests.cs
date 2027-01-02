namespace NetEvolve.HealthChecks.Tests.Unit.SystemResources;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SystemResources;
using TUnit.Mocks;

[TestGroup(nameof(SystemResources))]
public sealed class DiskSpaceHealthCheckTests
{
    private const string TestName = nameof(SystemResources);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var check = new DiskSpaceHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<DiskSpaceOptions>.Mock());

        // Act
        async Task Act() => _ = await check.CheckHealthAsync(null!, cancellationToken);

        // Assert
        _ = await Assert.ThrowsAsync<ArgumentNullException>("context", Act);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCancellationTokenIsCancelled_ShouldReturnUnhealthy()
    {
        // Arrange
        var check = new DiskSpaceHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<DiskSpaceOptions>.Mock());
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
        var check = new DiskSpaceHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<DiskSpaceOptions>.Mock());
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
    // Enough free space
    [Arguments(500, 100, 200, true, HealthStatus.Healthy, "SystemResources: Healthy")]
    // The limits themselves are still acceptable
    [Arguments(200, 100, 200, true, HealthStatus.Healthy, "SystemResources: Healthy")]
    [Arguments(
        199,
        100,
        200,
        true,
        HealthStatus.Degraded,
        "SystemResources: Only 199 MB are free, the minimum is 200 MB."
    )]
    [Arguments(
        100,
        100,
        200,
        true,
        HealthStatus.Degraded,
        "SystemResources: Only 100 MB are free, the minimum is 200 MB."
    )]
    [Arguments(
        99,
        100,
        200,
        true,
        HealthStatus.Unhealthy,
        "SystemResources: Only 99 MB are free, the minimum is 100 MB."
    )]
    // A threshold of zero is disabled
    [Arguments(0, 0, 200, true, HealthStatus.Degraded, "SystemResources: Only 0 MB are free, the minimum is 200 MB.")]
    [Arguments(150, 100, 0, true, HealthStatus.Healthy, "SystemResources: Healthy")]
    // A slow answer
    [Arguments(500, 100, 200, false, HealthStatus.Degraded, "SystemResources: Degraded")]
    [Arguments(
        99,
        100,
        200,
        false,
        HealthStatus.Unhealthy,
        "SystemResources: Only 99 MB are free, the minimum is 100 MB."
    )]
    public async Task Evaluate_Theory_Expected(
        long freeMegabytes,
        long unhealthyBelow,
        long degradedBelow,
        bool isTimelyResponse,
        HealthStatus expectedStatus,
        string expectedDescription
    )
    {
        // Arrange
        var options = new DiskSpaceOptions
        {
            UnhealthyBelowMegabytes = unhealthyBelow,
            DegradedBelowMegabytes = degradedBelow,
        };

        // Act
        var result = DiskSpaceHealthCheck.Evaluate(
            TestName,
            HealthStatus.Unhealthy,
            freeMegabytes,
            options,
            isTimelyResponse
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(expectedStatus);
            _ = await Assert.That(result.Description).IsEqualTo(expectedDescription);
        }
    }
}
