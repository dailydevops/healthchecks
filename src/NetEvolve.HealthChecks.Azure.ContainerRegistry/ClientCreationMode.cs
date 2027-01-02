namespace NetEvolve.HealthChecks.Azure.ContainerRegistry;

/// <summary>
/// Describes the mode used to create the <c>ContainerRegistryClient</c>.
/// </summary>
public enum ClientCreationMode
{
    /// <summary>
    /// Retrieves the <c>ContainerRegistryClient</c> from the <c>IServiceProvider</c>.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// Creates a new <c>ContainerRegistryClient</c> with the registered <c>TokenCredential</c>, or the <c>DefaultAzureCredential</c>.
    /// </summary>
    DefaultAzureCredentials = 1,
}
