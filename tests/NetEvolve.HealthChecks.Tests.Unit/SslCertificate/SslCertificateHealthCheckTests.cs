namespace NetEvolve.HealthChecks.Tests.Unit.SslCertificate;

using System;
using System.Net.Security;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SslCertificate;
using TUnit.Mocks;

[TestGroup(nameof(SslCertificate))]
public sealed class SslCertificateHealthCheckTests
{
    private const string TestName = nameof(SslCertificate);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var check = new SslCertificateHealthCheck(
            IServiceProvider.Mock(),
            IOptionsMonitor<SslCertificateOptions>.Mock()
        );

        // Act
        async Task Act() => _ = await check.CheckHealthAsync(null!, cancellationToken);

        // Assert
        _ = await Assert.ThrowsAsync<ArgumentNullException>("context", Act);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCancellationTokenIsCancelled_ShouldReturnUnhealthy()
    {
        // Arrange
        var check = new SslCertificateHealthCheck(
            IServiceProvider.Mock(),
            IOptionsMonitor<SslCertificateOptions>.Mock()
        );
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
        var check = new SslCertificateHealthCheck(
            IServiceProvider.Mock(),
            IOptionsMonitor<SslCertificateOptions>.Mock()
        );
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

    private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    [Test]
    // Valid for longer than the threshold
    [Arguments(SslPolicyErrors.None, 31, 30, null, null)]
    // Inside the threshold, the limit included
    [Arguments(SslPolicyErrors.None, 30, 30, HealthStatus.Degraded, "Test: The certificate expires on 2026-07-15.")]
    [Arguments(SslPolicyErrors.None, 1, 30, HealthStatus.Degraded, "Test: The certificate expires on 2026-06-16.")]
    // A threshold of zero disables the warning
    [Arguments(SslPolicyErrors.None, 1, 0, null, null)]
    // Expired, also at the very moment of the expiry
    [Arguments(SslPolicyErrors.None, 0, 30, HealthStatus.Unhealthy, "Test: The certificate expired on 2026-06-15.")]
    [Arguments(
        SslPolicyErrors.RemoteCertificateChainErrors,
        -1,
        30,
        HealthStatus.Unhealthy,
        "Test: The certificate expired on 2026-06-14."
    )]
    // Rejected by the platform, which is worse than an expiry that is near
    [Arguments(
        SslPolicyErrors.RemoteCertificateNameMismatch,
        1,
        30,
        HealthStatus.Unhealthy,
        "Test: The certificate is not valid: RemoteCertificateNameMismatch."
    )]
    [Arguments(
        SslPolicyErrors.RemoteCertificateChainErrors,
        365,
        30,
        HealthStatus.Unhealthy,
        "Test: The certificate is not valid: RemoteCertificateChainErrors."
    )]
    public async Task Evaluate_Theory_Expected(
        SslPolicyErrors errors,
        int daysUntilExpiry,
        int thresholdDays,
        HealthStatus? expectedStatus,
        string? expectedDescription
    )
    {
        // Act
        var result = SslCertificateHealthCheck.Evaluate(
            "Test",
            HealthStatus.Unhealthy,
            errors,
            Now.AddDays(daysUntilExpiry),
            Now,
            TimeSpan.FromDays(thresholdDays)
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result?.Status).IsEqualTo(expectedStatus);
            _ = await Assert.That(result?.Description).IsEqualTo(expectedDescription);
        }
    }

    [Test]
    public async Task Evaluate_WhenNoCertificateWasPresented_ReturnsUnhealthy()
    {
        // Act
        var result = SslCertificateHealthCheck.Evaluate(
            "Test",
            HealthStatus.Unhealthy,
            SslPolicyErrors.RemoteCertificateNotAvailable,
            null,
            Now,
            TimeSpan.FromDays(30)
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result?.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result?.Description).IsEqualTo("Test: The endpoint presented no certificate.");
        }
    }
}
