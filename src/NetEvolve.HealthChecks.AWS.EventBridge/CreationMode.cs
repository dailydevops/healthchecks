namespace NetEvolve.HealthChecks.AWS.EventBridge;

/// <summary>
/// Specifies the creation mode for the Amazon EventBridge health check client.
/// </summary>
public enum CreationMode
{
    /// <summary>
    /// Use basic authentication for client creation.
    /// </summary>
    BasicAuthentication = 0,
}
