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
public sealed class ProcessMemoryHealthCheckTests
{
    private const string TestName = nameof(SystemResources);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var check = new ProcessMemoryHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<ProcessMemoryOptions>.Mock());

        // Act
        async Task Act() => _ = await check.CheckHealthAsync(null!, cancellationToken);

        // Assert
        _ = await Assert.ThrowsAsync<ArgumentNullException>("context", Act);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCancellationTokenIsCancelled_ShouldReturnUnhealthy()
    {
        // Arrange
        var check = new ProcessMemoryHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<ProcessMemoryOptions>.Mock());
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
        var check = new ProcessMemoryHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<ProcessMemoryOptions>.Mock());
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
    [Arguments(50, 100, 200, true, HealthStatus.Healthy, "SystemResources: Healthy")]
    // The limits themselves are still acceptable
    [Arguments(100, 100, 200, true, HealthStatus.Healthy, "SystemResources: Healthy")]
    [Arguments(
        101,
        100,
        200,
        true,
        HealthStatus.Degraded,
        "SystemResources: The process uses 101 MB, the maximum is 100 MB."
    )]
    [Arguments(
        200,
        100,
        200,
        true,
        HealthStatus.Degraded,
        "SystemResources: The process uses 200 MB, the maximum is 100 MB."
    )]
    [Arguments(
        201,
        100,
        200,
        true,
        HealthStatus.Unhealthy,
        "SystemResources: The process uses 201 MB, the maximum is 200 MB."
    )]
    // A threshold of zero is disabled
    [Arguments(
        5000,
        100,
        0,
        true,
        HealthStatus.Degraded,
        "SystemResources: The process uses 5000 MB, the maximum is 100 MB."
    )]
    [Arguments(150, 0, 200, true, HealthStatus.Healthy, "SystemResources: Healthy")]
    // A slow answer
    [Arguments(50, 100, 200, false, HealthStatus.Degraded, "SystemResources: Degraded")]
    public async Task Evaluate_Theory_Expected(
        long usedMegabytes,
        long degradedAbove,
        long unhealthyAbove,
        bool isTimelyResponse,
        HealthStatus expectedStatus,
        string expectedDescription
    )
    {
        // Arrange
        var options = new ProcessMemoryOptions
        {
            DegradedAboveMegabytes = degradedAbove,
            UnhealthyAboveMegabytes = unhealthyAbove,
        };

        // Act
        var result = ProcessMemoryHealthCheck.Evaluate(
            TestName,
            HealthStatus.Unhealthy,
            usedMegabytes,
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
