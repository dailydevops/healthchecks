namespace NetEvolve.HealthChecks.Azure.DigitalTwin;

/// <summary>
/// Describes the mode used to create the <c>DigitalTwinsClient</c>.
/// </summary>
public enum ClientCreationMode
{
    /// <summary>
    /// Retrieves the <c>DigitalTwinsClient</c> from the <c>IServiceProvider</c>.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// Creates a new <c>DigitalTwinsClient</c> with the registered <c>TokenCredential</c>, or the <c>DefaultAzureCredential</c>.
    /// </summary>
    DefaultAzureCredentials = 1,
}
