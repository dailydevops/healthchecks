namespace NetEvolve.HealthChecks.Tests.Unit.Azure.DigitalTwin;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.DigitalTwin;

[TestGroup($"{nameof(Azure)}.{nameof(DigitalTwin)}")]
public sealed class DigitalTwinAvailableConfigureTests
{
    [Test]
    public void Configure_OnlyOptions_ThrowsArgumentException()
    {
        // Arrange
        var configure = CreateConfigure();
        var options = new DigitalTwinAvailableOptions();

        // Act / Assert
        _ = Assert.Throws<ArgumentException>("name", () => configure.Configure(options));
    }

    [Test]
    [MethodDataSource(nameof(GetInvalidOptions))]
    public async Task Validate_WhenOptionsAreInvalid_Fails(
        string expected,
        string? name,
        DigitalTwinAvailableOptions options
    )
    {
        // Act
        var result = CreateConfigure().Validate(name, options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo(expected);
        }
    }

    [Test]
    [MethodDataSource(nameof(GetValidOptions))]
    public async Task Validate_WhenOptionsAreValid_Succeeds(DigitalTwinAvailableOptions options)
    {
        // Act
        var result = CreateConfigure().Validate("name", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    public static IEnumerable<Func<(string, string?, DigitalTwinAvailableOptions)>> GetInvalidOptions()
    {
        yield return () => ("The name cannot be null or whitespace.", null, null!);
        yield return () => ("The name cannot be null or whitespace.", "\t", null!);
        yield return () => ("The option cannot be null.", "name", null!);
        yield return () =>
            (
                "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.",
                "name",
                new DigitalTwinAvailableOptions { Timeout = -2 }
            );
        yield return () =>
            (
                "The mode `13` is not supported.",
                "name",
                new DigitalTwinAvailableOptions { Mode = (ClientCreationMode)13 }
            );
        yield return () =>
            (
                "No service of type `DigitalTwinsClient` registered.",
                "name",
                new DigitalTwinAvailableOptions { Mode = ClientCreationMode.ServiceProvider }
            );
        yield return () =>
            (
                "No service of type `DigitalTwinsClient` registered.",
                "name",
                new DigitalTwinAvailableOptions { Mode = ClientCreationMode.ServiceProvider, KeyedService = "key" }
            );
        yield return () =>
            (
                "The service url cannot be null when using `DefaultAzureCredentials` mode.",
                "name",
                new DigitalTwinAvailableOptions { Mode = ClientCreationMode.DefaultAzureCredentials }
            );
        yield return () =>
            (
                "The service url must be an absolute url when using `DefaultAzureCredentials` mode.",
                "name",
                new DigitalTwinAvailableOptions
                {
                    Mode = ClientCreationMode.DefaultAzureCredentials,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                }
            );
    }

    public static IEnumerable<Func<DigitalTwinAvailableOptions>> GetValidOptions()
    {
        yield return () =>
            new DigitalTwinAvailableOptions
            {
                Mode = ClientCreationMode.DefaultAzureCredentials,
                ServiceUri = new Uri("https://unit-test.local"),
            };
    }

    private static DigitalTwinAvailableConfigure CreateConfigure() =>
        new(new ConfigurationBuilder().Build(), new ServiceCollection().BuildServiceProvider());
}
