namespace NetEvolve.HealthChecks.Tests.Unit.Azure.DataLake;

using System;
using global::Azure.Storage.Files.DataLake;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.DataLake;

[TestGroup($"{nameof(Azure)}.{nameof(DataLake)}")]
public sealed class DataLakeFileSystemAvailableConfigureTests
{
    [Test]
    public void Configure_OnlyOptions_ThrowsArgumentException()
    {
        // Arrange
        var services = new ServiceCollection();
        var configure = new DataLakeFileSystemAvailableConfigure(
            new ConfigurationBuilder().Build(),
            services.BuildServiceProvider()
        );
        var options = new DataLakeFileSystemAvailableOptions();

        // Act / Assert
        _ = Assert.Throws<ArgumentException>("name", () => configure.Configure(options));
    }

    [Test]
    [MethodDataSource(nameof(GetValidateTestCases))]
    public async Task Validate_Theory_Expected(
        bool expectedResult,
        string? expectedMessage,
        string? name,
        DataLakeFileSystemAvailableOptions options
    )
    {
        // Arrange
        var services = new ServiceCollection();
        var configure = new DataLakeFileSystemAvailableConfigure(
            new ConfigurationBuilder().Build(),
            services.BuildServiceProvider()
        );

        // Act
        var result = configure.Validate(name, options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Succeeded).IsEqualTo(expectedResult);
            _ = await Assert.That(result.FailureMessage).IsEqualTo(expectedMessage);
        }
    }

    public static IEnumerable<Func<(bool, string?, string?, DataLakeFileSystemAvailableOptions)>> GetValidateTestCases()
    {
        yield return () => (false, "The name cannot be null or whitespace.", null, null!);
        yield return () => (false, "The option cannot be null.", "name", null!);
        yield return () =>
            (
                false,
                "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.",
                "name",
                new DataLakeFileSystemAvailableOptions { Timeout = -2 }
            );
        yield return () =>
            (
                false,
                "The container name cannot be null or whitespace.",
                "name",
                new DataLakeFileSystemAvailableOptions()
            );
        yield return () =>
            (
                false,
                "The client creation mode cannot be null.",
                "name",
                new DataLakeFileSystemAvailableOptions { FileSystemName = "test" }
            );
        yield return () =>
            (
                false,
                "The mode `13` is not supported.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    Mode = (DataLakeClientCreationMode)13,
                    FileSystemName = "test",
                }
            );

        // Mode: ServiceProvider
        yield return () =>
            (
                false,
                $"No service of type `{nameof(DataLakeServiceClient)}` registered. Please execute `builder.AddAzureClients()`.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    Mode = DataLakeClientCreationMode.ServiceProvider,
                    FileSystemName = "test",
                }
            );

        // Mode: DefaultAzureCredentials
        yield return () =>
            (
                false,
                "The service url cannot be null when using `DefaultAzureCredentials` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    Mode = DataLakeClientCreationMode.DefaultAzureCredentials,
                    FileSystemName = "test",
                }
            );
        yield return () =>
            (
                false,
                "The service url must be an absolute url when using `DefaultAzureCredentials` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.DefaultAzureCredentials,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                }
            );
        yield return () =>
            (
                true,
                null,
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.DefaultAzureCredentials,
                    ServiceUri = new Uri("https://example.com", UriKind.Absolute),
                }
            );

        // Mode: ConnectionString
        yield return () =>
            (
                false,
                "The connection string cannot be null or whitespace when using `ConnectionString` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.ConnectionString,
                }
            );
        yield return () =>
            (
                true,
                null,
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.ConnectionString,
                    ConnectionString = "connectionString",
                }
            );

        // Mode: SharedKey
        yield return () =>
            (
                false,
                "The service url cannot be null when using `SharedKey` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.SharedKey,
                }
            );
        yield return () =>
            (
                false,
                "The service url must be an absolute url when using `SharedKey` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.SharedKey,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                }
            );
        yield return () =>
            (
                false,
                "The account name cannot be null or whitespace when using `SharedKey` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.SharedKey,
                    ServiceUri = new Uri("https://example.com", UriKind.Absolute),
                }
            );
        yield return () =>
            (
                false,
                "The account key cannot be null or whitespace when using `SharedKey` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.SharedKey,
                    ServiceUri = new Uri("https://example.com", UriKind.Absolute),
                    AccountName = "test",
                }
            );
        yield return () =>
            (
                true,
                null,
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.SharedKey,
                    ServiceUri = new Uri("https://example.com", UriKind.Absolute),
                    AccountName = "test",
                    AccountKey = "test",
                }
            );

        // Mode: AzureSasCredential
        yield return () =>
            (
                false,
                "The service url cannot be null when using `AzureSasCredential` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.AzureSasCredential,
                }
            );
        yield return () =>
            (
                false,
                "The service url must be an absolute url when using `AzureSasCredential` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.AzureSasCredential,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                }
            );
        yield return () =>
            (
                false,
                "The sas query token cannot be null or whitespace when using `AzureSasCredential` mode.",
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.AzureSasCredential,
                    ServiceUri = new Uri("https://absolute", UriKind.Absolute),
                }
            );
        yield return () =>
            (
                true,
                null,
                "name",
                new DataLakeFileSystemAvailableOptions
                {
                    FileSystemName = "test",
                    Mode = DataLakeClientCreationMode.AzureSasCredential,
                    ServiceUri = new Uri("https://absolute?query=test", UriKind.Absolute),
                }
            );
    }
}
