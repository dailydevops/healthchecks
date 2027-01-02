namespace NetEvolve.HealthChecks.Tests.Unit.OpenAI;

using System;
using global::OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OpenAI;

[TestGroup(nameof(OpenAI))]
public sealed class OpenAIConfigureTests
{
    [Test]
    [Arguments(null, null, true)]
    [Arguments(null, "", true)]
    [Arguments("key", "key", true)]
    [Arguments(null, "key", false)]
    [Arguments("key", null, false)]
    public async Task Validate_WhenServiceProviderMode_ShouldRequireTheClient(
        string? registeredKey,
        string? keyedService,
        bool expected
    )
    {
        // Arrange
        var client = new OpenAIClient("test");
        var configure = CreateConfigure(services => services.AddKeyedSingleton(registeredKey, client));
        var options = new OpenAIOptions { KeyedService = keyedService };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsEqualTo(expected);
    }

    [Test]
    public async Task Validate_WhenArgumentNameNull_ThrowArgumentNullException()
    {
        // Arrange
        var options = new OpenAIOptions();
        var configure = CreateConfigure();
        const string? name = default;

        // Act
        var result = configure.Validate(name, options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The name cannot be null or whitespace.");
        }
    }

    [Test]
    public async Task Validate_WhenArgumentOptionsNull_ThrowArgumentNullException()
    {
        // Arrange
        var configure = CreateConfigure();
        const string? name = "Test";
        var options = default(OpenAIOptions);

        // Act
        var result = configure.Validate(name, options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The option cannot be null.");
        }
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(" ")]
    public async Task Validate_WhenApiKeyIsMissing_ReturnsFailure(string? apiKey)
    {
        // Arrange
        var configure = CreateConfigure();
        const string? name = "Test";
        var options = new OpenAIOptions { ApiKey = apiKey, ClientMode = ClientMode.ApiKey };

        // Act
        var result = configure.Validate(name, options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The property ApiKey cannot be null or whitespace.");
        }
    }

    [Test]
    public async Task Validate_WhenEndpointIsRelative_ReturnsFailure()
    {
        // Arrange
        var configure = CreateConfigure();
        var options = new OpenAIOptions
        {
            ApiKey = "test",
            ClientMode = ClientMode.ApiKey,
            Endpoint = new Uri("/v1", UriKind.Relative),
        };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The property Endpoint must be an absolute URI.");
        }
    }

    [Test]
    public async Task Validate_WhenApiKeyModeWithoutEndpoint_Succeeds()
    {
        // Arrange
        var configure = CreateConfigure();
        var options = new OpenAIOptions { ApiKey = "test", ClientMode = ClientMode.ApiKey };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    [Test]
    public async Task Validate_WhenArgumentTimeoutLessThanInfinite_ThrowArgumentException()
    {
        // Arrange
        var configure = CreateConfigure();
        const string? name = "Test";
        var options = new OpenAIOptions { Endpoint = new Uri("http://localhost:11434"), Timeout = -2 };

        // Act
        var result = configure.Validate(name, options);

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
    public void Configure_WhenArgumentNameNull_ThrowArgumentNullException()
    {
        // Arrange
        var configure = CreateConfigure();
        const string? name = default;
        var options = new OpenAIOptions();

        // Act
        void Act() => configure.Configure(name, options);

        // Assert
        _ = Assert.Throws<ArgumentNullException>("name", Act);
    }

    [Test]
    public void Configure_WhenArgumentOptionsNull_ThrowArgumentNullException()
    {
        // Arrange
        var configure = CreateConfigure();
        var options = new OpenAIOptions();

        // Act
        void Act() => configure.Configure(options);

        // Assert
        _ = Assert.Throws<ArgumentException>("name", Act);
    }

    private static OpenAIConfigure CreateConfigure(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        configure?.Invoke(services);

        return new OpenAIConfigure(new ConfigurationBuilder().Build(), services.BuildServiceProvider());
    }
}
