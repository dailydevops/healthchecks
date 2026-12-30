namespace NetEvolve.HealthChecks.Tests.Unit.Garnet;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Garnet;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup(nameof(Garnet))]
[ExcludeFromCodeCoverage]
public class GarnetHealthCheckTests
{
    [Test]
    public async Task Validate_HealthCheck_IsRegistered()
    {
        // Arrange
        var healthCheck = typeof(GarnetHealthCheck);

        // Act
        var isRegistered = healthCheck.IsAssignableTo(typeof(IHealthCheck));

        // Assert
        _ = await Assert.That(isRegistered).IsTrue();
    }

    [Test]
    public async Task Validate_HealthCheck_IsIDisposable()
    {
        // Arrange
        var healthCheck = typeof(GarnetHealthCheck);

        // Act
        var isDisposable = healthCheck.IsAssignableTo(typeof(IDisposable));

        // Assert
        _ = await Assert.That(isDisposable).IsTrue();
    }

    [Test]
    public async Task CheckHealthAsync_WhenConnectionIsRefused_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var endpoint = new RefusedEndpoint();

        // Act
        var entry = await HealthCheckRunner.RunAsync(healthChecks => healthChecks.AddGarnet("Test", options =>
                {
                    options.Mode = ConnectionHandleMode.Create;
                    options.Hostname = "127.0.0.1";
                    options.Port = endpoint.Port;
                    options.Timeout = 10_000;
                }), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception?.Message).Contains("Failed to connect", StringComparison.Ordinal);
        }
    }
}
