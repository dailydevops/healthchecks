namespace NetEvolve.HealthChecks.AWS.CertificateManager;

/// <summary>
/// Specifies the creation mode for the AWS Certificate Manager health check client.
/// </summary>
public enum CreationMode
{
    /// <summary>
    /// Use basic authentication for client creation.
    /// </summary>
    BasicAuthentication = 0,
}
