namespace NetEvolve.HealthChecks.Tests.Unit.Ollama;

using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Ollama;
using OllamaSharp;

[TestGroup(nameof(Ollama))]
public sealed class OllamaConfigureTests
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
        using var client = new OllamaApiClient(new Uri("http://localhost:11434"));
        var configure = CreateConfigure(services => services.AddKeyedSingleton(registeredKey, client));
        var options = new OllamaOptions { KeyedService = keyedService };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsEqualTo(expected);
    }

    [Test]
    public async Task Validate_WhenArgumentNameNull_ThrowArgumentNullException()
    {
        // Arrange
        var options = new OllamaOptions();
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
        var options = default(OllamaOptions);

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
    public async Task Validate_WhenArgumentUriNull_ThrowArgumentException()
    {
        // Arrange
        var configure = CreateConfigure();
        const string? name = "Test";
        var options = new OllamaOptions { Uri = default, ClientMode = ClientMode.ServiceUrl };

        // Act
        var result = configure.Validate(name, options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo("The property Uri cannot be null.");
        }
    }

    [Test]
    public async Task Validate_WhenArgumentTimeoutLessThanInfinite_ThrowArgumentException()
    {
        // Arrange
        var configure = CreateConfigure();
        const string? name = "Test";
        var options = new OllamaOptions { Uri = new Uri("http://localhost:11434"), Timeout = -2 };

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
        var options = new OllamaOptions();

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
        var options = new OllamaOptions();

        // Act
        void Act() => configure.Configure(options);

        // Assert
        _ = Assert.Throws<ArgumentException>("name", Act);
    }

    private static OllamaConfigure CreateConfigure(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        configure?.Invoke(services);

        return new OllamaConfigure(new ConfigurationBuilder().Build(), services.BuildServiceProvider());
    }
}
