namespace NetEvolve.HealthChecks.Pinecone;

/// <summary>
/// Describes how the client of the health check is obtained.
/// </summary>
public enum ClientMode
{
    /// <summary>
    /// The health check uses the <c>PineconeClient</c> that is registered in the service provider.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// The health check creates the client from <see cref="PineconeOptions.ApiKey"/> and <see cref="PineconeOptions.Endpoint"/>.
    /// </summary>
    ApiKey,
}
