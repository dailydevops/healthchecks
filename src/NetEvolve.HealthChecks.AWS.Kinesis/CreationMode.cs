namespace NetEvolve.HealthChecks.AWS.Kinesis;

/// <summary>
/// Specifies the creation mode for the AWS Kinesis health check client.
/// </summary>
public enum CreationMode
{
    /// <summary>
    /// Use basic authentication for client creation.
    /// </summary>
    BasicAuthentication = 0,
}
