namespace NetEvolve.HealthChecks.Tests.Unit.Dns;

using System;
using Microsoft.Extensions.Configuration;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Dns;

[TestGroup(nameof(Dns))]
public sealed class DnsConfigureTests
{
    private static DnsConfigure CreateConfigure() => new(new ConfigurationBuilder().Build());

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(" ")]
    public async Task Validate_WhenNameIsMissing_ReturnsFailure(string? name)
    {
        // Act
        var result = CreateConfigure().Validate(name, new DnsOptions { HostName = "localhost" });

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
    public async Task Validate_WhenHostNameIsMissing_ReturnsFailure(string? hostName)
    {
        // Act
        var result = CreateConfigure().Validate("Test", new DnsOptions { HostName = hostName });

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The host name cannot be null or whitespace.");
    }

    [Test]
    [Arguments("host name")]
    [Arguments("http://localhost")]
    [Arguments("localhost/path")]
    public async Task Validate_WhenHostNameIsInvalid_ReturnsFailure(string hostName)
    {
        // Act
        var result = CreateConfigure().Validate("Test", new DnsOptions { HostName = hostName });

        // Assert
        _ = await Assert.That(result.FailureMessage).IsEqualTo("The host name is not a valid host name.");
    }

    [Test]
    public async Task Validate_WhenTimeoutIsLessThanInfinite_ReturnsFailure()
    {
        // Act
        var result = CreateConfigure().Validate("Test", new DnsOptions { HostName = "localhost", Timeout = -2 });

        // Assert
        _ = await Assert
            .That(result.FailureMessage)
            .IsEqualTo("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
    }

    [Test]
    public async Task Validate_WhenExpectedAddressIsInvalid_ReturnsFailure()
    {
        // Arrange
        var options = new DnsOptions { HostName = "localhost" };
        options.ExpectedAddresses.Add("127.0.0.1");
        options.ExpectedAddresses.Add("not-an-address");

        // Act
        var result = CreateConfigure().Validate("Test", options);

        // Assert
        _ = await Assert
            .That(result.FailureMessage)
            .IsEqualTo("The expected address `not-an-address` is not a valid IP address.");
    }

    [Test]
    public async Task Validate_WhenOptionsAreValid_Succeeds()
    {
        // Arrange
        var options = new DnsOptions { HostName = "localhost", Timeout = -1 };
        options.ExpectedAddresses.Add("127.0.0.1");
        options.ExpectedAddresses.Add("::1");

        // Act
        var result = CreateConfigure().Validate("Test", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    [Test]
    public void Configure_WhenNameIsNull_ThrowArgumentNullException()
    {
        // Act
        void Act() => CreateConfigure().Configure(null, new DnsOptions());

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
                    ["HealthChecks:Dns:Test:HostName"] = "localhost",
                    ["HealthChecks:Dns:Test:ExpectedAddresses:0"] = "127.0.0.1",
                    ["HealthChecks:Dns:Test:Timeout"] = "250",
                }
            )
            .Build();
        var options = new DnsOptions();

        // Act
        new DnsConfigure(configuration).Configure("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.HostName).IsEqualTo("localhost");
            _ = await Assert.That(options.ExpectedAddresses).IsEquivalentTo(["127.0.0.1"]);
            _ = await Assert.That(options.Timeout).IsEqualTo(250);
        }
    }
}
