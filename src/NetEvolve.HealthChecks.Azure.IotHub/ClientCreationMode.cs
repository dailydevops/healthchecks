namespace NetEvolve.HealthChecks.Azure.IotHub;

/// <summary>
/// Describes the mode used to create the <c>ServiceClient</c>.
/// </summary>
public enum ClientCreationMode
{
    /// <summary>
    /// Retrieves the <c>ServiceClient</c> from the <c>IServiceProvider</c>.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// Creates a new <c>ServiceClient</c> with the registered <c>TokenCredential</c>, or the <c>DefaultAzureCredential</c>.
    /// </summary>
    DefaultAzureCredentials = 1,

    /// <summary>
    /// Creates a new <c>ServiceClient</c> with a connection string.
    /// </summary>
    ConnectionString = 2,
}
