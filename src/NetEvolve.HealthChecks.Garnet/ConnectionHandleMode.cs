namespace NetEvolve.HealthChecks.Garnet;

/// <summary>
/// Specifies the mode of handling connections.
/// </summary>
public enum ConnectionHandleMode
{
    /// <summary>
    /// Specifies that the connection is handled by the service provider.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// Specifies that the health check creates its own connection once per name and reuses it.
    /// </summary>
    Create,
}
