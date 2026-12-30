namespace NetEvolve.HealthChecks.Tests.Unit.OCI.ObjectStorage;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.ObjectStorage;

[TestGroup($"{nameof(OCI)}.{nameof(ObjectStorage)}")]
public sealed class ObjectStorageOptionsConfigureTests
{
    [Test]
    public void Configure_WhenArgumentNameNull_ThrowArgumentException()
    {
        // Arrange
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new ObjectStorageOptions();

        // Act
        void Act() => configure.Configure(null, options);

        // Assert
        _ = Assert.Throws<ArgumentException>("name", Act);
    }

    [Test]
    public async Task Configure_WhenArgumentNameEmpty_ThrowArgumentException()
    {
        // Arrange
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new ObjectStorageOptions();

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
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new ObjectStorageOptions();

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
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new ObjectStorageOptions { NamespaceName = "test", BucketName = "test" };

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
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());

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
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new ObjectStorageOptions
        {
            NamespaceName = "test",
            BucketName = "test",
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
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new ObjectStorageOptions { NamespaceName = "test", BucketName = "test" };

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
            { "HealthChecks:OCI:ObjectStorage:Test:Timeout", "1000" },
            { "HealthChecks:OCI:ObjectStorage:Test:KeyedService", "test-key" },
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var configure = new ObjectStorageOptionsConfigure(configuration);
        var options = new ObjectStorageOptions();

        // Act
        configure.Configure("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(1000);
            _ = await Assert.That(options.KeyedService).IsEqualTo("test-key");
        }
    }

    [Test]
    public async Task Validate_WhenNamespaceNameNull_ReturnFailure()
    {
        // Arrange
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new ObjectStorageOptions { };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The namespace name cannot be null or whitespace.");
        }
    }

    [Test]
    public async Task Validate_WhenBucketNameNull_ReturnFailure()
    {
        // Arrange
        var configure = new ObjectStorageOptionsConfigure(new ConfigurationBuilder().Build());
        var options = new ObjectStorageOptions { NamespaceName = "test" };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The bucket name cannot be null or whitespace.");
        }
    }
}
