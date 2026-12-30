namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Files;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Files;

[TestGroup($"{nameof(Azure)}.{nameof(Files)}")]
public sealed class FileShareAvailableConfigureTests
{
    [Test]
    public void Configure_OnlyOptions_ThrowsArgumentException()
    {
        // Arrange
        var configure = CreateConfigure();
        var options = new FileShareAvailableOptions();

        // Act / Assert
        _ = Assert.Throws<ArgumentException>("name", () => configure.Configure(options));
    }

    [Test]
    [MethodDataSource(nameof(GetInvalidOptions))]
    public async Task Validate_WhenOptionsAreInvalid_Fails(
        string expected,
        string? name,
        FileShareAvailableOptions options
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
    public async Task Validate_WhenOptionsAreValid_Succeeds(FileShareAvailableOptions options)
    {
        // Act
        var result = CreateConfigure().Validate("name", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    public static IEnumerable<Func<(string, string?, FileShareAvailableOptions)>> GetInvalidOptions()
    {
        yield return () => ("The name cannot be null or whitespace.", null, null!);
        yield return () => ("The name cannot be null or whitespace.", "\t", null!);
        yield return () => ("The option cannot be null.", "name", null!);
        yield return () =>
            (
                "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.",
                "name",
                new FileShareAvailableOptions { Timeout = -2 }
            );
        yield return () => ("The share name cannot be null or whitespace.", "name", new FileShareAvailableOptions());
        yield return () =>
            (
                "The mode `13` is not supported.",
                "name",
                new FileShareAvailableOptions { ShareName = "test", Mode = (ClientCreationMode)13 }
            );
        yield return () =>
            (
                "No service of type `ShareServiceClient` registered.",
                "name",
                new FileShareAvailableOptions { ShareName = "test", Mode = ClientCreationMode.ServiceProvider }
            );
        yield return () =>
            (
                "No service of type `ShareServiceClient` registered.",
                "name",
                new FileShareAvailableOptions
                {
                    ShareName = "test",
                    Mode = ClientCreationMode.ServiceProvider,
                    KeyedService = "key",
                }
            );
        yield return () =>
            (
                "The service url cannot be null when using `DefaultAzureCredentials` mode.",
                "name",
                new FileShareAvailableOptions { ShareName = "test", Mode = ClientCreationMode.DefaultAzureCredentials }
            );
        yield return () =>
            (
                "The service url must be an absolute url when using `DefaultAzureCredentials` mode.",
                "name",
                new FileShareAvailableOptions
                {
                    ShareName = "test",
                    Mode = ClientCreationMode.DefaultAzureCredentials,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                }
            );
        yield return () =>
            (
                "The connection string cannot be null or whitespace when using `ConnectionString` mode.",
                "name",
                new FileShareAvailableOptions { ShareName = "test", Mode = ClientCreationMode.ConnectionString }
            );
        yield return () =>
            (
                "The service url cannot be null when using `SharedKey` mode.",
                "name",
                new FileShareAvailableOptions { ShareName = "test", Mode = ClientCreationMode.SharedKey }
            );
        yield return () =>
            (
                "The service url must be an absolute url when using `SharedKey` mode.",
                "name",
                new FileShareAvailableOptions
                {
                    ShareName = "test",
                    Mode = ClientCreationMode.SharedKey,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                }
            );
        yield return () =>
            (
                "The account name cannot be null or whitespace when using `SharedKey` mode.",
                "name",
                new FileShareAvailableOptions
                {
                    ShareName = "test",
                    Mode = ClientCreationMode.SharedKey,
                    ServiceUri = new Uri("https://unit-test.local"),
                }
            );
        yield return () =>
            (
                "The account key cannot be null or whitespace when using `SharedKey` mode.",
                "name",
                new FileShareAvailableOptions
                {
                    ShareName = "test",
                    Mode = ClientCreationMode.SharedKey,
                    ServiceUri = new Uri("https://unit-test.local"),
                    AccountName = "test",
                }
            );
        yield return () =>
            (
                "The service url cannot be null when using `AzureSasCredential` mode.",
                "name",
                new FileShareAvailableOptions { ShareName = "test", Mode = ClientCreationMode.AzureSasCredential }
            );
        yield return () =>
            (
                "The service url must be an absolute url when using `AzureSasCredential` mode.",
                "name",
                new FileShareAvailableOptions
                {
                    ShareName = "test",
                    Mode = ClientCreationMode.AzureSasCredential,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                }
            );
        yield return () =>
            (
                "The sas query token cannot be null or whitespace when using `AzureSasCredential` mode.",
                "name",
                new FileShareAvailableOptions
                {
                    ShareName = "test",
                    Mode = ClientCreationMode.AzureSasCredential,
                    ServiceUri = new Uri("https://unit-test.local"),
                }
            );
    }

    public static IEnumerable<Func<FileShareAvailableOptions>> GetValidOptions()
    {
        yield return () =>
            new FileShareAvailableOptions
            {
                ShareName = "test",
                Mode = ClientCreationMode.DefaultAzureCredentials,
                ServiceUri = new Uri("https://unit-test.local"),
            };
        yield return () =>
            new FileShareAvailableOptions
            {
                ShareName = "test",
                Mode = ClientCreationMode.ConnectionString,
                ConnectionString = "test",
            };
        yield return () =>
            new FileShareAvailableOptions
            {
                ShareName = "test",
                Mode = ClientCreationMode.SharedKey,
                ServiceUri = new Uri("https://unit-test.local"),
                AccountName = "test",
                AccountKey = "test",
            };
        yield return () =>
            new FileShareAvailableOptions
            {
                ShareName = "test",
                Mode = ClientCreationMode.AzureSasCredential,
                ServiceUri = new Uri("https://unit-test.local?sig=test"),
            };
    }

    private static FileShareAvailableConfigure CreateConfigure() =>
        new(new ConfigurationBuilder().Build(), new ServiceCollection().BuildServiceProvider());
}
