namespace NetEvolve.HealthChecks.AWS.ECR;

/// <summary>
/// Specifies the creation mode for the Amazon ECR health check client.
/// </summary>
public enum CreationMode
{
    /// <summary>
    /// Use basic authentication for client creation.
    /// </summary>
    BasicAuthentication = 0,
}
