namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Search;

using System;
using global::Azure;
using global::Azure.Search.Documents;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Search;

[TestGroup($"{nameof(Azure)}.{nameof(Search)}")]
public sealed class SearchAvailableConfigureTests
{
    [Test]
    public void Configure_OnlyOptions_ThrowsArgumentException()
    {
        // Arrange
        var services = new ServiceCollection();
        var configure = new SearchAvailableConfigure(
            new ConfigurationBuilder().Build(),
            services.BuildServiceProvider()
        );
        var options = new SearchAvailableOptions();

        // Act / Assert
        _ = Assert.Throws<ArgumentException>("name", () => configure.Configure(options));
    }

    [Test]
    [MethodDataSource(nameof(GetValidateTestCases))]
    public async Task Validate_Theory_Expected(
        bool expectedResult,
        string? expectedMessage,
        string? name,
        SearchAvailableOptions options
    )
    {
        // Arrange
        var services = new ServiceCollection();
        var configure = new SearchAvailableConfigure(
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

    [Test]
    public async Task Validate_WhenModeServiceProviderWithoutIndexName_ShouldSucceed()
    {
        // Arrange
        await using var serviceProvider = new ServiceCollection()
            .AddSingleton(
                new SearchClient(
                    new Uri("https://unit-test.search.windows.net"),
                    "test-index",
                    new AzureKeyCredential("unit-test-key")
                )
            )
            .BuildServiceProvider();
        var configure = new SearchAvailableConfigure(new ConfigurationBuilder().Build(), serviceProvider);
        var options = new SearchAvailableOptions { Mode = ClientCreationMode.ServiceProvider };

        // Act
        var result = configure.Validate("test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.FailureMessage).IsNull();
            _ = await Assert.That(result.Succeeded).IsTrue();
        }
    }

    public static IEnumerable<Func<(bool, string?, string?, SearchAvailableOptions)>> GetValidateTestCases()
    {
        yield return () => (false, "The name cannot be null or whitespace.", null, null!);
        yield return () => (false, "The name cannot be null or whitespace.", "\t", null!);
        yield return () => (false, "The option cannot be null.", "name", null!);
        yield return () =>
            (
                false,
                "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.",
                "name",
                new SearchAvailableOptions { Timeout = -2 }
            );
        yield return () =>
            (
                false,
                "The index name cannot be null or whitespace.",
                "name",
                new SearchAvailableOptions { IndexName = null }
            );
        yield return () =>
            (
                false,
                "The client creation mode cannot be null.",
                "name",
                new SearchAvailableOptions { IndexName = "test" }
            );
        yield return () =>
            (
                false,
                "The mode `13` is not supported.",
                "name",
                new SearchAvailableOptions { Mode = (ClientCreationMode)13, IndexName = "test" }
            );

        // Model: ServiceProvider
        yield return () =>
            (
                false,
                $"No service of type `{nameof(SearchClient)}` registered. Please execute `builder.AddAzureClients()`.",
                "name",
                new SearchAvailableOptions { Mode = ClientCreationMode.ServiceProvider, IndexName = "test" }
            );

        // Mode: DefaultAzureCredentials
        yield return () =>
            (
                false,
                "The index name cannot be null or whitespace.",
                "name",
                new SearchAvailableOptions { Mode = ClientCreationMode.DefaultAzureCredentials }
            );
        yield return () =>
            (
                false,
                "The service url cannot be null when using `DefaultAzureCredentials` mode.",
                "name",
                new SearchAvailableOptions { Mode = ClientCreationMode.DefaultAzureCredentials, IndexName = "test" }
            );
        yield return () =>
            (
                false,
                "The service url must be an absolute url when using `DefaultAzureCredentials` mode.",
                "name",
                new SearchAvailableOptions
                {
                    Mode = ClientCreationMode.DefaultAzureCredentials,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                    IndexName = "test",
                }
            );
        yield return () =>
            (
                true,
                null,
                "name",
                new SearchAvailableOptions
                {
                    Mode = ClientCreationMode.DefaultAzureCredentials,
                    ServiceUri = new Uri("https://example.search.windows.net", UriKind.Absolute),
                    IndexName = "test",
                }
            );

        // Mode: AzureKeyCredential
        yield return () =>
            (
                false,
                "The index name cannot be null or whitespace.",
                "name",
                new SearchAvailableOptions { Mode = ClientCreationMode.AzureKeyCredential }
            );
        yield return () =>
            (
                false,
                "The service url cannot be null when using `AzureKeyCredential` mode.",
                "name",
                new SearchAvailableOptions { Mode = ClientCreationMode.AzureKeyCredential, IndexName = "test" }
            );
        yield return () =>
            (
                false,
                "The service url must be an absolute url when using `AzureKeyCredential` mode.",
                "name",
                new SearchAvailableOptions
                {
                    Mode = ClientCreationMode.AzureKeyCredential,
                    ServiceUri = new Uri("/relative", UriKind.Relative),
                    IndexName = "test",
                }
            );
        yield return () =>
            (
                false,
                "The api key cannot be null or whitespace when using `AzureKeyCredential` mode.",
                "name",
                new SearchAvailableOptions
                {
                    Mode = ClientCreationMode.AzureKeyCredential,
                    ServiceUri = new Uri("https://example.search.windows.net", UriKind.Absolute),
                    ApiKey = null,
                    IndexName = "test",
                }
            );
        yield return () =>
            (
                true,
                null,
                "name",
                new SearchAvailableOptions
                {
                    Mode = ClientCreationMode.AzureKeyCredential,
                    ServiceUri = new Uri("https://example.search.windows.net", UriKind.Absolute),
                    ApiKey = "test-key",
                    IndexName = "test",
                }
            );
    }
}
