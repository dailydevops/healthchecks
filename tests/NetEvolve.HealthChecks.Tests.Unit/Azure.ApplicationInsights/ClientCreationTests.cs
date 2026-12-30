namespace NetEvolve.HealthChecks.Tests.Unit.Azure.ApplicationInsights;

using Microsoft.ApplicationInsights;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.ApplicationInsights;

[TestGroup($"{nameof(Azure)}.{nameof(ApplicationInsights)}")]
public sealed class ClientCreationTests
{
    [Test]
    public async Task CreateTelemetryClient_WhenConnectionStringMode_ShouldReturnClient()
    {
        // Arrange
        var options = new ApplicationInsightsAvailabilityOptions
        {
            Mode = ApplicationInsightsClientCreationMode.ConnectionString,
            ConnectionString =
                "InstrumentationKey=12345678-1234-1234-1234-123456789abc;IngestionEndpoint=https://westus-0.in.applicationinsights.azure.com/",
        };

        // Act
        var client = ClientCreation.CreateTelemetryClient(options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(client).IsNotNull();
            _ = await Assert.That(client).IsTypeOf<TelemetryClient>();
            _ = await Assert.That(client.TelemetryConfiguration.ConnectionString).IsEqualTo(options.ConnectionString);
        }
    }

    [Test]
    public async Task CreateTelemetryClient_WhenInstrumentationKeyMode_ShouldReturnClient()
    {
        // Arrange
        var options = new ApplicationInsightsAvailabilityOptions
        {
            Mode = ApplicationInsightsClientCreationMode.InstrumentationKey,
            InstrumentationKey = "12345678-1234-1234-1234-123456789abc",
        };

        // Act
        var client = ClientCreation.CreateTelemetryClient(options);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(client).IsNotNull();
            _ = await Assert.That(client).IsTypeOf<TelemetryClient>();
            _ = await Assert
                .That(client.TelemetryConfiguration.ConnectionString)
                .IsEqualTo($"InstrumentationKey={options.InstrumentationKey}");
        }
    }

    [Test]
    [Arguments(ApplicationInsightsClientCreationMode.ConnectionString)]
    [Arguments(ApplicationInsightsClientCreationMode.InstrumentationKey)]
    public async Task CreateTelemetryClient_WhenLiveMetricsAreNotConfigured_ShouldDisableThem(
        ApplicationInsightsClientCreationMode mode
    )
    {
        // Arrange
        var options = CreateOptions(mode);

        // Act
        using var configuration = ClientCreation.CreateTelemetryClient(options).TelemetryConfiguration;

        // Assert
        _ = await Assert.That(configuration.EnableLiveMetrics).IsFalse();
    }

    [Test]
    [Arguments(ApplicationInsightsClientCreationMode.ConnectionString)]
    [Arguments(ApplicationInsightsClientCreationMode.InstrumentationKey)]
    public async Task CreateTelemetryClient_WhenLiveMetricsAreEnabledByTheUser_ShouldKeepThem(
        ApplicationInsightsClientCreationMode mode
    )
    {
        // Arrange
        bool? valueBefore = null;
        var options = CreateOptions(mode);
        options.ConfigureConfiguration = configuration =>
        {
            valueBefore = configuration.EnableLiveMetrics;
            configuration.EnableLiveMetrics = true;
        };

        // Act
        using var configuration = ClientCreation.CreateTelemetryClient(options).TelemetryConfiguration;

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(valueBefore).IsFalse();
            _ = await Assert.That(configuration.EnableLiveMetrics).IsTrue();
        }
    }

    private static ApplicationInsightsAvailabilityOptions CreateOptions(ApplicationInsightsClientCreationMode mode) =>
        new()
        {
            Mode = mode,
            ConnectionString =
                "InstrumentationKey=00000000-0000-0000-0000-000000000001;IngestionEndpoint=http://127.0.0.1:1/",
            InstrumentationKey = "00000000-0000-0000-0000-000000000001",
        };

    [Test]
    public void CreateTelemetryClient_WhenInvalidMode_ThrowsException()
    {
        // Arrange
        var options = new ApplicationInsightsAvailabilityOptions { Mode = (ApplicationInsightsClientCreationMode)999 };

        // Act & Assert
        _ = Assert.Throws<System.Diagnostics.UnreachableException>(() => ClientCreation.CreateTelemetryClient(options));
    }

    [Test]
    public async Task GetTelemetryClient_WhenCalledMultipleTimes_ShouldReturnSameInstance()
    {
        // Arrange
        using var clientCreation = new ClientCreation();
        var options = new ApplicationInsightsAvailabilityOptions
        {
            Mode = ApplicationInsightsClientCreationMode.ConnectionString,
            ConnectionString =
                "InstrumentationKey=12345678-1234-1234-1234-123456789abc;IngestionEndpoint=https://westus-0.in.applicationinsights.azure.com/",
        };
        var serviceProvider = new ServiceCollection().BuildServiceProvider();
        const string name = "test";

        // Act
        var client1 = clientCreation.GetTelemetryClient(name, options, serviceProvider);
        var client2 = clientCreation.GetTelemetryClient(name, options, serviceProvider);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(client1).IsNotNull();
            _ = await Assert.That(client2).IsNotNull();
            _ = await Assert.That(client1).IsEqualTo(client2);
        }
    }
}
