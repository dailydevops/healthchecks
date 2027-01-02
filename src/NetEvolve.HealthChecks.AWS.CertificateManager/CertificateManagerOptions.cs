namespace NetEvolve.HealthChecks.AWS.CertificateManager;

using Amazon;
using Amazon.Runtime;

/// <summary>
/// Represents configuration options for the AWS Certificate Manager health check.
/// </summary>
public sealed record CertificateManagerOptions
{
    /// <summary>
    /// Gets or sets the AWS access key used for authentication.
    /// </summary>
    public string? AccessKey { get; set; }

    /// <summary>
    /// Gets or sets the creation mode for the ACM client.
    /// </summary>
    /// <remarks>
    /// Required if <see cref="AccessKey"/> or <see cref="SecretKey"/> is set.
    /// Without a mode, the default AWS credentials are used.
    /// </remarks>
    public CreationMode? Mode { get; set; }

    /// <summary>
    /// Gets or sets the ARN of the certificate.
    /// </summary>
    public string? CertificateArn { get; set; }

    /// <summary>
    /// Gets or sets the time span before the expiry date in which the certificate is reported as degraded. Default is 30 days.
    /// </summary>
    /// <remarks><see cref="TimeSpan.Zero"/> turns the warning off.</remarks>
    public TimeSpan ExpiryThreshold { get; set; } = TimeSpan.FromDays(30);

    /// <summary>
    /// Gets or sets the AWS region. If <see cref="ServiceUrl"/> is set as well, the region is only used to sign requests.
    /// </summary>
    public RegionEndpoint? RegionEndpoint { get; set; }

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
    /// Gets or sets the timeout in milliseconds for the health check operation. Default is 100 ms.
    /// </summary>
    public int Timeout { get; set; } = 100;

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
