namespace NetEvolve.HealthChecks.AWS.SecretsManager;

/// <summary>
/// Specifies the creation mode for the AWS SecretsManager health check client.
/// </summary>
public enum CreationMode
{
    /// <summary>
    /// Use basic authentication for client creation.
    /// </summary>
    BasicAuthentication = 0,
}
