namespace NetEvolve.HealthChecks.Tests.Unit.SslCertificate;

using System;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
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

    [Test]
    [Arguments(X509ChainStatusFlags.Revoked, 365, "Test: The certificate is revoked.")]
    [Arguments(
        X509ChainStatusFlags.Revoked | X509ChainStatusFlags.UntrustedRoot,
        365,
        "Test: The certificate is revoked."
    )]
    [Arguments(
        X509ChainStatusFlags.RevocationStatusUnknown,
        365,
        "Test: The revocation status of the certificate cannot be checked."
    )]
    [Arguments(
        X509ChainStatusFlags.RevocationStatusUnknown | X509ChainStatusFlags.OfflineRevocation,
        365,
        "Test: The revocation status of the certificate cannot be checked."
    )]
    // Another problem of the chain is not hidden by the unknown revocation status
    [Arguments(
        X509ChainStatusFlags.RevocationStatusUnknown | X509ChainStatusFlags.UntrustedRoot,
        365,
        "Test: The certificate is not valid: RemoteCertificateChainErrors."
    )]
    // An expired certificate is reported as expired
    [Arguments(X509ChainStatusFlags.Revoked, -1, "Test: The certificate expired on 2026-06-14.")]
    public async Task Evaluate_WithChainStatus_Expected(
        X509ChainStatusFlags chainStatus,
        int daysUntilExpiry,
        string expectedDescription
    )
    {
        // Act
        var result = SslCertificateHealthCheck.Evaluate(
            "Test",
            HealthStatus.Unhealthy,
            SslPolicyErrors.RemoteCertificateChainErrors,
            Now.AddDays(daysUntilExpiry),
            Now,
            TimeSpan.FromDays(30),
            chainStatus
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result?.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result?.Description).IsEqualTo(expectedDescription);
        }
    }

    [Test]
    [Arguments(true, X509RevocationMode.Online)]
    [Arguments(false, X509RevocationMode.NoCheck)]
    public async Task CreateAuthenticationOptions_Theory_Expected(
        bool checkCertificateRevocation,
        X509RevocationMode expectedMode
    )
    {
        // Arrange
        var chainPolicy = new X509ChainPolicy();
        var options = new SslCertificateOptions
        {
            Host = "localhost",
            CheckCertificateRevocation = checkCertificateRevocation,
            ChainPolicy = chainPolicy,
        };

        // Act
        var result = SslCertificateHealthCheck.CreateAuthenticationOptions(
            options,
            new SslCertificateHealthCheck.CertificateResult()
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.TargetHost).IsEqualTo("localhost");
            _ = await Assert.That(result.CertificateRevocationCheckMode).IsEqualTo(expectedMode);
            _ = await Assert.That(result.CertificateChainPolicy).IsSameReferenceAs(chainPolicy);
            _ = await Assert.That(result.RemoteCertificateValidationCallback).IsNotNull();
        }
    }
}
