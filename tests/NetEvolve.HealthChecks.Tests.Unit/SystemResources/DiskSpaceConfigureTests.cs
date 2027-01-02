namespace NetEvolve.HealthChecks.Tests.Unit.SystemResources;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SystemResources;

[TestGroup(nameof(SystemResources))]
public sealed class DiskSpaceConfigureTests
{
    // A fully qualified path has a different form on every operating system.
    private static readonly string Root = Path.GetPathRoot(AppContext.BaseDirectory)!;

    private static DiskSpaceConfigure CreateConfigure() => new(new ConfigurationBuilder().Build());

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(" ")]
    public async Task Validate_WhenNameIsMissing_ReturnsFailure(string? name)
    {
        // Act
        var result = CreateConfigure()
            .Validate(name, new DiskSpaceOptions { Path = Root, UnhealthyBelowMegabytes = 1 });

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
    public async Task Validate_WhenPathIsMissing_ReturnsFailure(string? path)
    {
        // Act
        var result = CreateConfigure()
            .Validate("Test", new DiskSpaceOptions { Path = path, UnhealthyBelowMegabytes = 1 });

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The path cannot be null or whitespace.");
    }

    [Test]
    [Arguments("data")]
    [Arguments("./data")]
    public async Task Validate_WhenPathIsRelative_ReturnsFailure(string path)
    {
        // Act
        var result = CreateConfigure()
            .Validate("Test", new DiskSpaceOptions { Path = path, UnhealthyBelowMegabytes = 1 });

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The path must be fully qualified.");
    }

    [Test]
    [Arguments(-1, 1, 1000, "The thresholds cannot be negative.")]
    [Arguments(1, -1, 1000, "The thresholds cannot be negative.")]
    [Arguments(0, 0, 1000, "At least one threshold must be greater than 0.")]
    [Arguments(100, 100, 1000, "The threshold for degraded must be greater than the threshold for unhealthy.")]
    [Arguments(100, 200, 1000, "The threshold for degraded must be greater than the threshold for unhealthy.")]
    [Arguments(
        200,
        100,
        -2,
        "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout."
    )]
    public async Task Validate_WhenValuesAreInvalid_ReturnsFailure(
        long degradedBelow,
        long unhealthyBelow,
        int timeout,
        string expectedMessage
    )
    {
        // Arrange
        var options = new DiskSpaceOptions
        {
            Path = Root,
            DegradedBelowMegabytes = degradedBelow,
            UnhealthyBelowMegabytes = unhealthyBelow,
            Timeout = timeout,
        };

        // Act
        var result = CreateConfigure().Validate("Test", options);

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo(expectedMessage);
    }

    [Test]
    [Arguments(200, 100, 1000)]
    [Arguments(200, 0, 0)]
    [Arguments(0, 100, -1)]
    public async Task Validate_WhenOptionsAreValid_Succeeds(long degradedBelow, long unhealthyBelow, int timeout)
    {
        // Arrange
        var options = new DiskSpaceOptions
        {
            Path = Root,
            DegradedBelowMegabytes = degradedBelow,
            UnhealthyBelowMegabytes = unhealthyBelow,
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
        void Act() => CreateConfigure().Configure(null, new DiskSpaceOptions());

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
                    ["HealthChecks:DiskSpace:Test:Path"] = Root,
                    ["HealthChecks:DiskSpace:Test:DegradedBelowMegabytes"] = "2048",
                    ["HealthChecks:DiskSpace:Test:UnhealthyBelowMegabytes"] = "512",
                    ["HealthChecks:DiskSpace:Test:Timeout"] = "250",
                }
            )
            .Build();
        var options = new DiskSpaceOptions();

        // Act
        new DiskSpaceConfigure(configuration).Configure("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Path).IsEqualTo(Root);
            _ = await Assert.That(options.DegradedBelowMegabytes).IsEqualTo(2048);
            _ = await Assert.That(options.UnhealthyBelowMegabytes).IsEqualTo(512);
            _ = await Assert.That(options.Timeout).IsEqualTo(250);
        }
    }
}
