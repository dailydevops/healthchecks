namespace NetEvolve.HealthChecks.Tests.Unit.Azure.IotHub;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.IotHub;

[TestGroup($"{nameof(Azure)}.{nameof(IotHub)}")]
public sealed class IotHubAvailableConfigureTests
{
    [Test]
    public void Configure_OnlyOptions_ThrowsArgumentException()
    {
        // Arrange
        var configure = CreateConfigure();
        var options = new IotHubAvailableOptions();

        // Act / Assert
        _ = Assert.Throws<ArgumentException>("name", () => configure.Configure(options));
    }

    [Test]
    [MethodDataSource(nameof(GetInvalidOptions))]
    public async Task Validate_WhenOptionsAreInvalid_Fails(
        string expected,
        string? name,
        IotHubAvailableOptions options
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
    public async Task Validate_WhenOptionsAreValid_Succeeds(IotHubAvailableOptions options)
    {
        // Act
        var result = CreateConfigure().Validate("name", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    public static IEnumerable<Func<(string, string?, IotHubAvailableOptions)>> GetInvalidOptions()
    {
        yield return () => ("The name cannot be null or whitespace.", null, null!);
        yield return () => ("The name cannot be null or whitespace.", "\t", null!);
        yield return () => ("The option cannot be null.", "name", null!);
        yield return () =>
            (
                "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.",
                "name",
                new IotHubAvailableOptions { Timeout = -2 }
            );
        yield return () =>
            ("The mode `13` is not supported.", "name", new IotHubAvailableOptions { Mode = (ClientCreationMode)13 });
        yield return () =>
            (
                "No service of type `ServiceClient` registered.",
                "name",
                new IotHubAvailableOptions { Mode = ClientCreationMode.ServiceProvider }
            );
        yield return () =>
            (
                "No service of type `ServiceClient` registered.",
                "name",
                new IotHubAvailableOptions { Mode = ClientCreationMode.ServiceProvider, KeyedService = "key" }
            );
        yield return () =>
            (
                "The host name cannot be null or whitespace when using `DefaultAzureCredentials` mode.",
                "name",
                new IotHubAvailableOptions { Mode = ClientCreationMode.DefaultAzureCredentials }
            );
        yield return () =>
            (
                "The connection string cannot be null or whitespace when using `ConnectionString` mode.",
                "name",
                new IotHubAvailableOptions { Mode = ClientCreationMode.ConnectionString }
            );
    }

    public static IEnumerable<Func<IotHubAvailableOptions>> GetValidOptions()
    {
        yield return () =>
            new IotHubAvailableOptions
            {
                Mode = ClientCreationMode.DefaultAzureCredentials,
                HostName = "unit-test.azure-devices.net",
            };
        yield return () =>
            new IotHubAvailableOptions { Mode = ClientCreationMode.ConnectionString, ConnectionString = "test" };
    }

    private static IotHubAvailableConfigure CreateConfigure() =>
        new(new ConfigurationBuilder().Build(), new ServiceCollection().BuildServiceProvider());
}
