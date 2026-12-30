namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using TUnit.Mocks;

public sealed class ProbeLimitTests
{
    private const string TestName = "Test";

    [Test]
    [Arguments(0, 30_000)]
    [Arguments(100, 30_000)]
    [Arguments(30_001, 30_001)]
    public async Task CheckHealthAsync_WhenClientIgnoresTheToken_ShouldEndAtTheLimit(
        int timeout,
        int expectedLimit,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var probeToken = CancellationToken.None;
        var timeProvider = new ShortLimitTimeProvider();
        var check = CreateCheck(timeout, timeProvider, async token =>
        {
            probeToken = token;
            await Task.Delay(Timeout.InfiniteTimeSpan, CancellationToken.None);
            return true;
        });

        // Act
        var result = await CheckAsync(check, HealthStatus.Degraded, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(timeProvider.Limit).IsEqualTo(TimeSpan.FromMilliseconds(expectedLimit));
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Degraded);
            _ = await Assert
                .That(result.Description)
                .IsEqualTo($"Test: No response within the limit of {expectedLimit} ms.");
            _ = await Assert.That(probeToken.IsCancellationRequested).IsTrue();
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenTimeoutIsInfinite_ShouldHaveNoLimit(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var timeProvider = new ShortLimitTimeProvider();
        var check = CreateCheck(Timeout.Infinite, timeProvider, async token =>
        {
            await Task.Delay(500, token);
            return true;
        });

        // Act
        var result = await CheckAsync(check, HealthStatus.Unhealthy, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(timeProvider.Limit).IsNull();
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Healthy);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenAnswerIsLateButWithinTheLimit_ShouldReturnDegraded(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var check = CreateCheck(100, TimeProvider.System, static _ => Task.FromResult(false));

        // Act
        var result = await CheckAsync(check, HealthStatus.Unhealthy, cancellationToken);

        // Assert
        _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Degraded);
    }

    [Test]
    public async Task CheckHealthAsync_WhenClientThrowsItsOwnTimeout_ShouldReportThatException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var exception = new TimeoutException("The client gave up.");
        var check = CreateCheck(100, TimeProvider.System, _ => throw exception);

        // Act
        var result = await CheckAsync(check, HealthStatus.Unhealthy, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Exception).IsSameReferenceAs(exception);
            _ = await Assert.That(result.Description).IsEqualTo("Test: Unexpected error.");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenCallerCancels_ShouldThrowInsteadOfReportingTheLimit(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var check = CreateCheck(100, TimeProvider.System, static async _ =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, CancellationToken.None);
            return true;
        });
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var callerToken = caller.Token;

        // Act
        async Task Act()
        {
            var probe = CheckAsync(check, HealthStatus.Unhealthy, callerToken);
            await caller.CancelAsync();
            _ = await probe;
        }

        // Assert
        var exception = await Assert.That(Act).Throws<OperationCanceledException>();
        _ = await Assert.That(exception!.CancellationToken).IsEqualTo(callerToken);
    }

    private static ProbeHealthCheck CreateCheck(
        int timeout,
        TimeProvider timeProvider,
        Func<CancellationToken, Task<bool>> probe
    )
    {
        var optionsMonitor = IOptionsMonitor<ProbeOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(new ProbeOptions { Timeout = timeout, Probe = probe });

        return new ProbeHealthCheck(IServiceProvider.Mock().Object, optionsMonitor.Object)
        {
            TimeProvider = timeProvider,
        };
    }

    private static Task<HealthCheckResult> CheckAsync(
        ProbeHealthCheck check,
        HealthStatus failureStatus,
        CancellationToken cancellationToken
    ) =>
        check
            .CheckHealthAsync(
                new HealthCheckContext
                {
                    Registration = new HealthCheckRegistration(TestName, check, failureStatus, null),
                },
                cancellationToken
            )
            .WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None);
}
