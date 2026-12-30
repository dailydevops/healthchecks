namespace NetEvolve.HealthChecks.AWS.SystemsManager;

/// <summary>
/// Specifies the creation mode for the AWS SystemsManager health check client.
/// </summary>
public enum CreationMode
{
    /// <summary>
    /// Use basic authentication for client creation.
    /// </summary>
    BasicAuthentication = 0,
}
