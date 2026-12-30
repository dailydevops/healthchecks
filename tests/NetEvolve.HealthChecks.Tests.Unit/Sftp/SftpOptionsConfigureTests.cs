namespace NetEvolve.HealthChecks.Tests.Unit.Sftp;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Sftp;

[TestGroup(nameof(Sftp))]
public sealed class SftpOptionsConfigureTests
{
    [Test]
    public void Configure_WhenArgumentNameNull_ThrowArgumentException()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions();

        // Act
        void Act() => configure.Configure(null, options);

        // Assert
        _ = Assert.Throws<ArgumentException>("name", Act);
    }

    [Test]
    public async Task Configure_WhenArgumentNameEmpty_ThrowArgumentException()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions();

        // Act
        void Act() => configure.Configure(string.Empty, options);

        // Assert
        var ex = Assert.Throws<ArgumentException>("name", Act);
        _ = await Assert
            .That(ex.Message)
            .StartsWith("The value cannot be an empty string or composed entirely of whitespace.");
    }

    [Test]
    public async Task Configure_WhenArgumentNameWhiteSpace_ThrowArgumentException()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions();

        // Act
        void Act() => configure.Configure(" ", options);

        // Assert
        var ex = Assert.Throws<ArgumentException>("name", Act);
        _ = await Assert
            .That(ex.Message)
            .StartsWith("The value cannot be an empty string or composed entirely of whitespace.");
    }

    [Test]
    public async Task Validate_WhenNameNull_ReturnFailure()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions
        {
            Host = "localhost",
            HostKeyFingerprint = "SHA256:test",
            Username = "user",
            Password = "password",
        };

        // Act
        var result = configure.Validate(null, options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The name cannot be null or whitespace.");
        }
    }

    [Test]
    public async Task Validate_WhenOptionsNull_ReturnFailure()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());

        // Act
        var result = configure.Validate("Test", null!);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The option cannot be null.");
        }
    }

    [Test]
    public async Task Validate_WhenTimeoutLessThanInfinite_ReturnFailure()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions
        {
            Host = "localhost",
            HostKeyFingerprint = "SHA256:test",
            Username = "user",
            Password = "password",
            Timeout = -2,
        };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert
                .That(result.FailureMessage)
                .IsEqualTo(
                    "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout."
                );
        }
    }

    [Test]
    public async Task Validate_WhenOptionsValid_ReturnSuccess()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions
        {
            Host = "localhost",
            HostKeyFingerprint = "SHA256:test",
            Username = "user",
            Password = "password",
        };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        _ = await Assert.That(result).IsEqualTo(ValidateOptionsResult.Success);
    }

    [Test]
    public async Task Configure_WhenConfigurationAvailable_ExpectedValues()
    {
        // Arrange
        var values = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            { "HealthChecks:Sftp:Test:Timeout", "1000" },
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var configure = new SftpOptionsConfigure(configuration);
        var options = new SftpOptions();

        // Act
        configure.Configure("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(1000);
        }
    }

    [Test]
    public async Task Validate_WhenHostNull_ReturnFailure()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions { };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The host cannot be null or whitespace.");
        }
    }

    [Test]
    public async Task Validate_WhenPortInvalid_ReturnFailure()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions { Host = "localhost", Port = 0 };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The port must be between 1 and 65535.");
        }
    }

    [Test]
    public async Task Validate_WhenHostKeyFingerprintNull_ReturnFailure()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions
        {
            Host = "localhost",
            Username = "user",
            Password = "password",
        };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert
                .That(result.FailureMessage)
                .IsEqualTo(
                    "The host key fingerprint cannot be null or whitespace, unless untrusted host keys are allowed."
                );
        }
    }

    [Test]
    public async Task Validate_WhenUsernameNull_ReturnFailure()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions
        {
            Host = "localhost",
            HostKeyFingerprint = "test",
            Password = "password",
        };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The user name cannot be null or whitespace.");
        }
    }

    [Test]
    public async Task Validate_WhenPasswordAndPrivateKeyPathNull_ReturnFailure()
    {
        // Arrange
        var configure = new SftpOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new SftpOptions
        {
            Host = "localhost",
            HostKeyFingerprint = "test",
            Username = "user",
        };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert
                .That(result.FailureMessage)
                .IsEqualTo("Either the password or the path of the private key must be set.");
        }
    }
}
