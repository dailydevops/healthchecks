namespace NetEvolve.HealthChecks.Grpc;

/// <summary>
/// Describes how the client of the health check is obtained.
/// </summary>
public enum ClientMode
{
    /// <summary>
    /// The health check uses the <c>Health.HealthClient</c> that is registered in the service provider.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// The health check creates a channel to <see cref="GrpcOptions.Address"/>.
    /// </summary>
    Address,
}
