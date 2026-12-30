namespace NetEvolve.HealthChecks.Azure.Files;

/// <summary>
/// Describes the mode used to create the <c>ShareServiceClient</c>.
/// </summary>
public enum ClientCreationMode
{
    /// <summary>
    /// Retrieves the <c>ShareServiceClient</c> from the <c>IServiceProvider</c>.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// Creates a new <c>ShareServiceClient</c> with the registered <c>TokenCredential</c>, or the <c>DefaultAzureCredential</c>.
    /// </summary>
    DefaultAzureCredentials = 1,

    /// <summary>
    /// Creates a new <c>ShareServiceClient</c> with a connection string.
    /// </summary>
    ConnectionString = 2,

    /// <summary>
    /// Creates a new <c>ShareServiceClient</c> with the account name and the account key.
    /// </summary>
    SharedKey = 3,

    /// <summary>
    /// Creates a new <c>ShareServiceClient</c> with the SAS token of the service uri.
    /// </summary>
    AzureSasCredential = 4,
}
