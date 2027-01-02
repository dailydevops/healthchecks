namespace NetEvolve.HealthChecks.Tests.Unit.Grpc;

using System;
using global::Grpc.Health.V1;
using global::Grpc.Net.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Grpc;

[TestGroup(nameof(Grpc))]
public sealed class GrpcConfigureTests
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
        using var channel = GrpcChannel.ForAddress("http://localhost:50051");
        var client = new Health.HealthClient(channel);
        var configure = CreateConfigure(services => services.AddKeyedSingleton(registeredKey, client));
        var options = new GrpcOptions { KeyedService = keyedService };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsEqualTo(expected);
    }

    [Test]
    public async Task Validate_WhenArgumentNameNull_ThrowArgumentNullException()
    {
        // Arrange
        var options = new GrpcOptions();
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
        var options = default(GrpcOptions);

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
    [Arguments(null, "The property Address cannot be null.")]
    [Arguments("localhost:50051/relative", "The property Address must use the scheme http or https.")]
    [Arguments("/relative", "The property Address must be an absolute URI.")]
    [Arguments("ftp://localhost", "The property Address must use the scheme http or https.")]
    public async Task Validate_WhenAddressIsInvalid_ReturnsFailure(string? address, string expectedMessage)
    {
        // Arrange
        var configure = CreateConfigure();
        var options = new GrpcOptions
        {
            Address = address is null ? null : new Uri(address, UriKind.RelativeOrAbsolute),
            ClientMode = ClientMode.Address,
        };

        // Act
        var result = configure.Validate("Test", options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Failed).IsTrue();
            _ = await Assert.That(result.FailureMessage).IsEqualTo(expectedMessage);
        }
    }

    [Test]
    [Arguments("http://localhost:50051")]
    [Arguments("https://localhost")]
    public async Task Validate_WhenAddressIsValid_Succeeds(string address)
    {
        // Arrange
        var options = new GrpcOptions { Address = new Uri(address), ClientMode = ClientMode.Address };

        // Act
        var result = CreateConfigure().Validate("Test", options);

        // Assert
        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    [Test]
    public async Task Validate_WhenArgumentTimeoutLessThanInfinite_ThrowArgumentException()
    {
        // Arrange
        var configure = CreateConfigure();
        const string? name = "Test";
        var options = new GrpcOptions
        {
            Address = new Uri("http://localhost:50051"),
            ClientMode = ClientMode.Address,
            Timeout = -2,
        };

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
        var options = new GrpcOptions();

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
        var options = new GrpcOptions();

        // Act
        void Act() => configure.Configure(options);

        // Assert
        _ = Assert.Throws<ArgumentException>("name", Act);
    }

    private static GrpcConfigure CreateConfigure(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        configure?.Invoke(services);

        return new GrpcConfigure(new ConfigurationBuilder().Build(), services.BuildServiceProvider());
    }
}
