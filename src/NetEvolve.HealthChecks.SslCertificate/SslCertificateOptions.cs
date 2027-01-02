namespace NetEvolve.HealthChecks.SslCertificate;

using System;
using System.Security.Cryptography.X509Certificates;

/// <summary>
/// Options for <see cref="SslCertificateHealthCheck"/>.
/// </summary>
public sealed record SslCertificateOptions
{
    /// <summary>
    /// Gets or sets the host name of the endpoint. It is required.
    /// </summary>
    /// <remarks>The certificate must be valid for this name.</remarks>
    public string? Host { get; set; }

    /// <summary>
    /// Gets or sets the port of the endpoint. Default is 443.
    /// </summary>
    public int Port { get; set; } = 443;

    /// <summary>
    /// Gets or sets the time span before the expiry date in which the health check reports <c>Degraded</c>.
    /// Default is 30 days.
    /// </summary>
    /// <remarks><see cref="TimeSpan.Zero"/> disables this warning.</remarks>
    public TimeSpan ExpiryThreshold { get; set; } = TimeSpan.FromDays(30);

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the health check. Default is 5000 ms.
    /// </summary>
    public int Timeout { get; set; } = 5000;

    /// <summary>
    /// Gets or sets the policy that the platform uses to build the certificate chain.
    /// </summary>
    /// <remarks>
    /// The tests use it to trust the root of their own certificates. It is not public, so that an application
    /// cannot weaken the validation by configuration.
    /// </remarks>
    internal X509ChainPolicy? ChainPolicy { get; set; }
}
