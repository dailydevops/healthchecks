namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using TUnit.Mocks;

public sealed class SqlHealthCheckTimeoutTests
{
    private const string TestName = "SlowOpen";

    [Test]
    [Arguments(50, HealthStatus.Degraded)]
    [Arguments(30_000, HealthStatus.Healthy)]
    [Arguments(Timeout.Infinite, HealthStatus.Healthy)]
    public async Task CheckHealthAsync_WhenAsyncOpenIsSlow_ShouldRespectTimeout(
        int timeout,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var check = new SlowOpenAsyncHealthCheck(CreateOptionsMonitor(timeout));

        var result = await check.CheckHealthAsync(CreateContext(check), cancellationToken);

        _ = await Assert.That(result.Status).IsEqualTo(expected);
    }

    [Test]
    [Arguments(50, HealthStatus.Degraded)]
    [Arguments(30_000, HealthStatus.Healthy)]
    [Arguments(Timeout.Infinite, HealthStatus.Healthy)]
    public async Task CheckHealthAsync_WhenSyncOpenIsSlow_ShouldRespectTimeout(
        int timeout,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var check = new SlowOpenSyncHealthCheck(CreateOptionsMonitor(timeout));

        var result = await check.CheckHealthAsync(CreateContext(check), cancellationToken);

        _ = await Assert.That(result.Status).IsEqualTo(expected);
    }

    [Test]
    [Arguments(50, 1, HealthStatus.Unhealthy)] // The connection timeout ends the wait
    [Arguments(30_000, 1, HealthStatus.Healthy)] // The longer timeout of the options applies
    [Arguments(50, 0, HealthStatus.Degraded)] // A connection timeout of zero does not limit the wait
    public async Task CheckHealthAsync_WhenAsyncOpenExceedsConnectionTimeout_ShouldLimitTheWait(
        int timeout,
        int connectionTimeout,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var check = new SlowOpenAsyncHealthCheck(
            CreateOptionsMonitor(timeout, $"Data Source=:memory:;Default Timeout={connectionTimeout}")
        );

        var result = await check.CheckHealthAsync(CreateContext(check), cancellationToken);

        _ = await Assert.That(result.Status).IsEqualTo(expected);
    }

    // SlowOpenConnection only implements the synchronous Open, like the connections of several drivers.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CheckHealthAsync_WhenCancelledDuringSynchronousOpen_ShouldNotWaitForOpen(
        bool asyncImplementation,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = CreateOptionsMonitor(Timeout.Infinite);
        IHealthCheck check = asyncImplementation
            ? new SlowOpenAsyncHealthCheck(optionsMonitor)
            : new SlowOpenSyncHealthCheck(optionsMonitor);
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var callerToken = caller.Token;

        // Act, a probe that waits for the connection would complete without an exception
        async Task Act()
        {
            var probe = check.CheckHealthAsync(CreateContext(check), callerToken);
            await caller.CancelAsync();
            _ = await probe;
        }

        // Assert
        _ = await Assert.That(Act).Throws<OperationCanceledException>();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CheckHealthAsync_WhenSynchronousOpenExceedsTheLimit_ShouldReturnUnhealthy(
        bool asyncImplementation,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = CreateOptionsMonitor(100);
        var timeProvider = new ShortLimitTimeProvider();
        IHealthCheck check = asyncImplementation
            ? new SlowOpenAsyncHealthCheck(optionsMonitor) { TimeProvider = timeProvider }
            : new SlowOpenSyncHealthCheck(optionsMonitor) { TimeProvider = timeProvider };

        // Act
        var result = await check.CheckHealthAsync(CreateContext(check), cancellationToken);

        // Assert
        _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: No response within the limit of 30000 ms.");
    }

    private static IOptionsMonitor<SlowOpenOptions> CreateOptionsMonitor(
        int timeout,
        string connectionString = "Data Source=:memory:"
    )
    {
        var optionsMonitor = IOptionsMonitor<SlowOpenOptions>.Mock();
        _ = optionsMonitor
            .Get(TestName)
            .Returns(new SlowOpenOptions { ConnectionString = connectionString, Timeout = timeout });

        return optionsMonitor.Object;
    }

    private static HealthCheckContext CreateContext(IHealthCheck check) =>
        new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };
}
