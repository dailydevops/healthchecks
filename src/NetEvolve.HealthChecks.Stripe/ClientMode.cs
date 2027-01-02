namespace NetEvolve.HealthChecks.Stripe;

/// <summary>
/// Describes how the client of the health check is obtained.
/// </summary>
public enum ClientMode
{
    /// <summary>
    /// The health check uses the <c>IStripeClient</c> that is registered in the service provider.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// The health check creates the client from <see cref="StripeOptions.ApiKey"/> and <see cref="StripeOptions.Endpoint"/>.
    /// </summary>
    ApiKey,
}
