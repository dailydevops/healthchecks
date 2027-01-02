namespace NetEvolve.HealthChecks.OpenAI;

/// <summary>
/// Describes how the client of the health check is obtained.
/// </summary>
public enum ClientMode
{
    /// <summary>
    /// The health check uses the <c>OpenAIClient</c> that is registered in the service provider.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// The health check creates the client from <see cref="OpenAIOptions.ApiKey"/> and <see cref="OpenAIOptions.Endpoint"/>.
    /// </summary>
    ApiKey,
}
