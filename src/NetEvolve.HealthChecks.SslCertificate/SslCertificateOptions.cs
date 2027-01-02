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
    /// Gets or sets a value indicating whether the health check asks the certificate authority if the certificate
    /// is revoked. Default is <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// The health check reports <c>Unhealthy</c> if the certificate is revoked, and also if the revocation status
    /// cannot be checked. The value is ignored if <see cref="ChainPolicy"/> is set.
    /// </remarks>
    public bool CheckCertificateRevocation { get; set; } = true;

    /// <summary>
    /// Gets or sets the policy that the platform uses to build the certificate chain, for example to trust the root
    /// of a private certificate authority. Default is <see langword="null"/>, which uses the policy of the platform.
    /// </summary>
    /// <remarks>
    /// A policy can weaken the validation of the certificate. It can be set by code only, values from the
    /// configuration are ignored. Its <see cref="X509ChainPolicy.RevocationMode"/> replaces
    /// <see cref="CheckCertificateRevocation"/>.
    /// </remarks>
    public X509ChainPolicy? ChainPolicy { get; set; }
}
