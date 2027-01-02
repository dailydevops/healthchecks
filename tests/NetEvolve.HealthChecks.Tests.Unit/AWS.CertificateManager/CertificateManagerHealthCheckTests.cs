namespace NetEvolve.HealthChecks.Tests.Unit.AWS.CertificateManager;

using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.CertificateManager;

[TestGroup($"{nameof(AWS)}.{nameof(CertificateManager)}")]
public sealed class CertificateManagerHealthCheckTests
{
    private static readonly DateTimeOffset _now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Test]
    [Arguments("ISSUED", 31, 30, null, null)]
    [Arguments("ISSUED", null, 30, null, null)]
    [Arguments("ISSUED", 1, 0, null, null)]
    [Arguments("ISSUED", 30, 30, HealthStatus.Degraded, "test: The certificate expires on 2027-01-31.")]
    [Arguments("ISSUED", 0, 30, HealthStatus.Unhealthy, "test: The certificate expired on 2027-01-01.")]
    [Arguments("ISSUED", -1, 0, HealthStatus.Unhealthy, "test: The certificate expired on 2026-12-31.")]
    [Arguments("EXPIRED", 31, 30, HealthStatus.Unhealthy, "test: Unexpected certificate status: EXPIRED.")]
    [Arguments(
        "PENDING_VALIDATION",
        null,
        30,
        HealthStatus.Unhealthy,
        "test: Unexpected certificate status: PENDING_VALIDATION."
    )]
    [Arguments(null, 31, 30, HealthStatus.Unhealthy, "test: Unexpected certificate status: .")]
    public async Task Evaluate_Theory_Expected(
        string? status,
        int? expiresInDays,
        int thresholdInDays,
        HealthStatus? expectedStatus,
        string? expectedDescription
    )
    {
        // Arrange
        DateTimeOffset? expiresOn = expiresInDays is { } days ? _now.AddDays(days) : null;

        // Act
        var result = CertificateManagerHealthCheck.Evaluate(
            "test",
            HealthStatus.Unhealthy,
            status,
            expiresOn,
            _now,
            TimeSpan.FromDays(thresholdInDays)
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result?.Status).IsEqualTo(expectedStatus);
            _ = await Assert.That(result?.Description).IsEqualTo(expectedDescription);
        }
    }
}
