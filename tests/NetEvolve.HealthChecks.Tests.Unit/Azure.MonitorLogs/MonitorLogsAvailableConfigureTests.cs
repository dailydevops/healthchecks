namespace NetEvolve.HealthChecks.Tests.Unit.Azure.MonitorLogs;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.MonitorLogs;

[TestGroup($"{nameof(Azure)}.{nameof(MonitorLogs)}")]
public sealed class MonitorLogsAvailableConfigureTests
{
    [Test]
    public void Configure_OnlyOptions_ThrowsArgumentException()
    {
        // Arrange
        var configure = CreateConfigure();
        var options = new MonitorLogsAvailableOptions();

        // Act / Assert
        _ = Assert.Throws<ArgumentException>("name", () => configure.Configure(options));
    }

    [Test]
    [MethodDataSource(nameof(GetInvalidOptions))]
    public async Task Validate_WhenOptionsAreInvalid_Fails(
        string expected,
        string? name,
        MonitorLogsAvailableOptions options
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
    public async Task Validate_WhenOptionsAreValid_Succeeds(MonitorLogsAvailableOptions options)
    {
        // Act
        var result = CreateConfigure().Validate("name", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    public static IEnumerable<Func<(string, string?, MonitorLogsAvailableOptions)>> GetInvalidOptions()
    {
        yield return () => ("The name cannot be null or whitespace.", null, null!);
        yield return () => ("The name cannot be null or whitespace.", "\t", null!);
        yield return () => ("The option cannot be null.", "name", null!);
        yield return () =>
            (
                "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.",
                "name",
                new MonitorLogsAvailableOptions { Timeout = -2 }
            );
        yield return () =>
            (
                "The workspace id cannot be null or whitespace.",
                "name",
                new MonitorLogsAvailableOptions { Mode = ClientCreationMode.DefaultAzureCredentials }
            );
        yield return () =>
            (
                "The workspace id cannot be null or whitespace.",
                "name",
                new MonitorLogsAvailableOptions { Mode = ClientCreationMode.DefaultAzureCredentials, WorkspaceId = " " }
            );
        yield return () =>
            (
                "The mode `13` is not supported.",
                "name",
                new MonitorLogsAvailableOptions { Mode = (ClientCreationMode)13, WorkspaceId = "workspace" }
            );
        yield return () =>
            (
                "No service of type `LogsQueryClient` registered.",
                "name",
                new MonitorLogsAvailableOptions { Mode = ClientCreationMode.ServiceProvider, WorkspaceId = "workspace" }
            );
        yield return () =>
            (
                "No service of type `LogsQueryClient` registered.",
                "name",
                new MonitorLogsAvailableOptions
                {
                    Mode = ClientCreationMode.ServiceProvider,
                    KeyedService = "key",
                    WorkspaceId = "workspace",
                }
            );
        yield return () =>
            (
                "The service url must be an absolute url when using `DefaultAzureCredentials` mode.",
                "name",
                new MonitorLogsAvailableOptions
                {
                    Mode = ClientCreationMode.DefaultAzureCredentials,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                    WorkspaceId = "workspace",
                }
            );
    }

    public static IEnumerable<Func<MonitorLogsAvailableOptions>> GetValidOptions()
    {
        // Without a service url the client uses the endpoint of the Azure public cloud.
        yield return () =>
            new MonitorLogsAvailableOptions
            {
                Mode = ClientCreationMode.DefaultAzureCredentials,
                WorkspaceId = "workspace",
            };
        yield return () =>
            new MonitorLogsAvailableOptions
            {
                Mode = ClientCreationMode.DefaultAzureCredentials,
                ServiceUri = new Uri("https://unit-test.invalid"),
                WorkspaceId = "workspace",
            };
    }

    private static MonitorLogsAvailableConfigure CreateConfigure() =>
        new(new ConfigurationBuilder().Build(), new ServiceCollection().BuildServiceProvider());
}
