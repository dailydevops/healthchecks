namespace NetEvolve.HealthChecks.Tests.Unit.SslCertificate;

using System;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Configuration;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SslCertificate;

[TestGroup(nameof(SslCertificate))]
public sealed class SslCertificateConfigureTests
{
    private static SslCertificateConfigure CreateConfigure() => new(new ConfigurationBuilder().Build());

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(" ")]
    public async Task Validate_WhenNameIsMissing_ReturnsFailure(string? name)
    {
        // Act
        var result = CreateConfigure().Validate(name, new SslCertificateOptions { Host = "localhost" });

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The name cannot be null or whitespace.");
    }

    [Test]
    public async Task Validate_WhenOptionsAreNull_ReturnsFailure()
    {
        // Act
        var result = CreateConfigure().Validate("Test", null!);

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The option cannot be null.");
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(" ")]
    public async Task Validate_WhenHostIsMissing_ReturnsFailure(string? host)
    {
        // Act
        var result = CreateConfigure().Validate("Test", new SslCertificateOptions { Host = host });

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The host cannot be null or whitespace.");
    }

    [Test]
    [Arguments("host name")]
    [Arguments("https://localhost")]
    [Arguments("localhost:443")]
    public async Task Validate_WhenHostIsInvalid_ReturnsFailure(string host)
    {
        // Act
        var result = CreateConfigure().Validate("Test", new SslCertificateOptions { Host = host });

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The host is not a valid host name.");
    }

    [Test]
    [Arguments(-1)]
    [Arguments(0)]
    [Arguments(65536)]
    public async Task Validate_WhenPortIsOutOfRange_ReturnsFailure(int port)
    {
        // Act
        var result = CreateConfigure().Validate("Test", new SslCertificateOptions { Host = "localhost", Port = port });

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The port must be a number from 1 to 65535.");
    }

    [Test]
    public async Task Validate_WhenExpiryThresholdIsNegative_ReturnsFailure()
    {
        // Arrange
        var options = new SslCertificateOptions { Host = "localhost", ExpiryThreshold = TimeSpan.FromDays(-1) };

        // Act
        var result = CreateConfigure().Validate("Test", options);

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The expiry threshold cannot be negative.");
    }

    [Test]
    public async Task Validate_WhenTimeoutIsLessThanInfinite_ReturnsFailure()
    {
        // Act
        var result = CreateConfigure().Validate("Test", new SslCertificateOptions { Host = "localhost", Timeout = -2 });

        // Assert
        _ = await Assert
            .That(result.FailureMessage)
            .IsEqualTo("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
    }

    [Test]
    [Arguments(1)]
    [Arguments(65535)]
    public async Task Validate_WhenOptionsAreValid_Succeeds(int port)
    {
        // Arrange
        var options = new SslCertificateOptions
        {
            Host = "localhost",
            Port = port,
            ExpiryThreshold = TimeSpan.Zero,
            Timeout = -1,
        };

        // Act
        var result = CreateConfigure().Validate("Test", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    [Test]
    public void Configure_WhenNameIsNull_ThrowArgumentNullException()
    {
        // Act
        void Act() => CreateConfigure().Configure(null, new SslCertificateOptions());

        // Assert
        _ = Assert.Throws<ArgumentNullException>("name", Act);
    }

    [Test]
    public async Task Configure_WhenConfigurationHasValues_BindsThem()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["HealthChecks:SslCertificate:Test:Host"] = "localhost",
                    ["HealthChecks:SslCertificate:Test:Port"] = "8443",
                    ["HealthChecks:SslCertificate:Test:ExpiryThreshold"] = "14.00:00:00",
                    ["HealthChecks:SslCertificate:Test:Timeout"] = "250",
                    ["HealthChecks:SslCertificate:Test:CheckCertificateRevocation"] = "false",
                }
            )
            .Build();
        var options = new SslCertificateOptions();

        // Act
        new SslCertificateConfigure(configuration).Configure("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Host).IsEqualTo("localhost");
            _ = await Assert.That(options.Port).IsEqualTo(8443);
            _ = await Assert.That(options.ExpiryThreshold).IsEqualTo(TimeSpan.FromDays(14));
            _ = await Assert.That(options.Timeout).IsEqualTo(250);
            _ = await Assert.That(options.CheckCertificateRevocation).IsFalse();
        }
    }

    private static IConfiguration CreateConfigurationWithChainPolicy() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["HealthChecks:SslCertificate:Test:Host"] = "localhost",
                    ["HealthChecks:SslCertificate:Test:ChainPolicy:RevocationMode"] = "NoCheck",
                    ["HealthChecks:SslCertificate:Test:ChainPolicy:VerificationFlags"] =
                        "AllowUnknownCertificateAuthority",
                }
            )
            .Build();

    [Test]
    public async Task Configure_WhenConfigurationHasChainPolicy_IgnoresIt()
    {
        // Arrange
        var options = new SslCertificateOptions();

        // Act
        new SslCertificateConfigure(CreateConfigurationWithChainPolicy()).Configure("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Host).IsEqualTo("localhost");
            _ = await Assert.That(options.ChainPolicy).IsNull();
        }
    }

    [Test]
    public async Task Configure_WhenConfigurationHasChainPolicy_DoesNotChangeThePolicyOfTheCode()
    {
        // Arrange
        var chainPolicy = new X509ChainPolicy();
        var options = new SslCertificateOptions { ChainPolicy = chainPolicy };

        // Act
        new SslCertificateConfigure(CreateConfigurationWithChainPolicy()).Configure("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.ChainPolicy).IsSameReferenceAs(chainPolicy);
            _ = await Assert.That(chainPolicy.RevocationMode).IsEqualTo(X509RevocationMode.Online);
            _ = await Assert.That(chainPolicy.VerificationFlags).IsEqualTo(X509VerificationFlags.NoFlag);
        }
    }
}
