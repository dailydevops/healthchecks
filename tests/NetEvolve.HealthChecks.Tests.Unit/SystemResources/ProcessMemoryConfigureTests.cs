namespace NetEvolve.HealthChecks.Tests.Unit.SystemResources;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SystemResources;

[TestGroup(nameof(SystemResources))]
public sealed class ProcessMemoryConfigureTests
{
    private static ProcessMemoryConfigure CreateConfigure() => new(new ConfigurationBuilder().Build());

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(" ")]
    public async Task Validate_WhenNameIsMissing_ReturnsFailure(string? name)
    {
        // Act
        var result = CreateConfigure().Validate(name, new ProcessMemoryOptions { UnhealthyAboveMegabytes = 1 });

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
    [Arguments(-1, 1, 1000, "The thresholds cannot be negative.")]
    [Arguments(1, -1, 1000, "The thresholds cannot be negative.")]
    [Arguments(0, 0, 1000, "At least one threshold must be greater than 0.")]
    [Arguments(100, 100, 1000, "The threshold for degraded must be less than the threshold for unhealthy.")]
    [Arguments(200, 100, 1000, "The threshold for degraded must be less than the threshold for unhealthy.")]
    [Arguments(
        100,
        200,
        -2,
        "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout."
    )]
    public async Task Validate_WhenValuesAreInvalid_ReturnsFailure(
        long degradedAbove,
        long unhealthyAbove,
        int timeout,
        string expectedMessage
    )
    {
        // Arrange
        var options = new ProcessMemoryOptions
        {
            DegradedAboveMegabytes = degradedAbove,
            UnhealthyAboveMegabytes = unhealthyAbove,
            Timeout = timeout,
        };

        // Act
        var result = CreateConfigure().Validate("Test", options);

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo(expectedMessage);
    }

    [Test]
    [Arguments(100, 200, 1000)]
    [Arguments(100, 0, 0)]
    [Arguments(0, 200, -1)]
    public async Task Validate_WhenOptionsAreValid_Succeeds(long degradedAbove, long unhealthyAbove, int timeout)
    {
        // Arrange
        var options = new ProcessMemoryOptions
        {
            DegradedAboveMegabytes = degradedAbove,
            UnhealthyAboveMegabytes = unhealthyAbove,
            Timeout = timeout,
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
        void Act() => CreateConfigure().Configure(null, new ProcessMemoryOptions());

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
                    ["HealthChecks:ProcessMemory:Test:DegradedAboveMegabytes"] = "512",
                    ["HealthChecks:ProcessMemory:Test:UnhealthyAboveMegabytes"] = "1024",
                    ["HealthChecks:ProcessMemory:Test:Timeout"] = "250",
                }
            )
            .Build();
        var options = new ProcessMemoryOptions();

        // Act
        new ProcessMemoryConfigure(configuration).Configure("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.DegradedAboveMegabytes).IsEqualTo(512);
            _ = await Assert.That(options.UnhealthyAboveMegabytes).IsEqualTo(1024);
            _ = await Assert.That(options.Timeout).IsEqualTo(250);
        }
    }
}
