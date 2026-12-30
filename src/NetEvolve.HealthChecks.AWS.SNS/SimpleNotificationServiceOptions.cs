namespace NetEvolve.HealthChecks.AWS.SNS;

using Amazon;
using Amazon.Runtime;

/// <summary>
/// Represents configuration options for the AWS SNS health check.
/// </summary>
public sealed record SimpleNotificationServiceOptions
{
    /// <summary>
    /// Gets or sets the AWS access key used for authentication.
    /// </summary>
    public string? AccessKey { get; set; }

    /// <summary>
    /// Gets or sets the creation mode for the SNS client.
    /// </summary>
    /// <remarks>
    /// Required if <see cref="AccessKey"/> or <see cref="SecretKey"/> is set.
    /// Without a mode, the default AWS credentials are used.
    /// </remarks>
    public CreationMode? Mode { get; set; }

    /// <summary>
    /// Gets or sets the AWS secret key used for authentication.
    /// </summary>
    public string? SecretKey { get; set; }

#pragma warning disable CA1056 // URI-like properties should not be strings
    /// <summary>
    /// Gets or sets the URL of the service. It takes precedence over the endpoint of <see cref="RegionEndpoint"/>.
    /// </summary>
    /// <remarks>Required if <see cref="RegionEndpoint"/> is not set.</remarks>
    public string? ServiceUrl { get; set; }
#pragma warning restore CA1056 // URI-like properties should not be strings

    /// <summary>
    /// Gets or sets the name of the SNS topic to check.
    /// </summary>
    public string? TopicName { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for the health check operation. Default is 100 ms.
    /// </summary>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets or sets the subscription of the SNS topic to check. Required.
    /// </summary>
    /// <remarks>
    /// The value is compared with the end of the subscription ARN, so it can be the complete ARN or its last part.
    /// </remarks>
    public string? Subscription { get; set; }

    /// <summary>
    /// Gets or sets the AWS region. If <see cref="ServiceUrl"/> is set as well, the region is only used to sign requests.
    /// </summary>
    public RegionEndpoint? RegionEndpoint { get; set; }

    /// <summary>
    /// Gets the AWS credentials based on the configured mode.
    /// </summary>
    /// <returns>The AWS credentials or <see langword="null"/> if not configured.</returns>
    internal AWSCredentials? GetCredentials() =>
        Mode switch
        {
            CreationMode.BasicAuthentication => new BasicAWSCredentials(AccessKey, SecretKey),
            _ => null,
        };
}
