namespace NetEvolve.HealthChecks.SslCertificate;

using System;
using System.Globalization;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SslCertificateOptions), true)]
internal sealed partial class SslCertificateHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SslCertificateOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeProvider = _serviceProvider.GetService<TimeProvider>() ?? TimeProvider.System;

        bool isTimelyResponse;
        (SslPolicyErrors Errors, DateTimeOffset? ExpiresOn) certificate;
        try
        {
            (isTimelyResponse, certificate) = await ReadCertificateAsync(options, cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (SocketException)
        {
            // The message of the exception depends on the operating system and on its language.
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"The endpoint `{options.Host}:{options.Port}` is not reachable."
            );
        }

        return Evaluate(
            name,
            failureStatus,
            certificate.Errors,
            certificate.ExpiresOn,
            timeProvider.GetUtcNow(),
            options.ExpiryThreshold
        ) ?? HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<(SslPolicyErrors Errors, DateTimeOffset? ExpiresOn)> ReadCertificateAsync(
        SslCertificateOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = new CertificateResult();

        using var client = new TcpClient();
        await client.ConnectAsync(options.Host!, options.Port, cancellationToken).ConfigureAwait(false);

        var stream = new SslStream(client.GetStream(), leaveInnerStreamOpen: false);
        await using (stream.ConfigureAwait(false))
        {
            var authentication = new SslClientAuthenticationOptions
            {
                TargetHost = options.Host,
                CertificateChainPolicy = options.ChainPolicy,
                // The callback belongs to this connection only. It records what the platform found and returns
                // the verdict of the platform unchanged, so it never accepts a certificate that the platform rejects.
                RemoteCertificateValidationCallback = (_, remoteCertificate, _, policyErrors) =>
                {
                    result.Errors = policyErrors;
                    if (remoteCertificate is X509Certificate2 x509)
                    {
                        result.ExpiresOn = new DateTimeOffset(x509.NotAfter.ToUniversalTime(), TimeSpan.Zero);
                    }

                    return policyErrors == SslPolicyErrors.None;
                },
            };

            try
            {
                await stream.AuthenticateAsClientAsync(authentication, cancellationToken).ConfigureAwait(false);
            }
            catch (AuthenticationException) when (result.Errors != SslPolicyErrors.None)
            {
                // The platform rejected the certificate. The errors are recorded and reported by the caller.
            }
        }

        return (result.Errors, result.ExpiresOn);
    }

    // The callback of the handshake writes to it.
    private sealed class CertificateResult
    {
        public SslPolicyErrors Errors { get; set; }

        public DateTimeOffset? ExpiresOn { get; set; }
    }

    /// <summary>
    /// Returns the result for a certificate that is not acceptable, or <see langword="null"/> if it is.
    /// </summary>
    internal static HealthCheckResult? Evaluate(
        string name,
        HealthStatus failureStatus,
        SslPolicyErrors errors,
        DateTimeOffset? expiresOn,
        DateTimeOffset now,
        TimeSpan expiryThreshold
    )
    {
        if (expiresOn is not { } expiry)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The endpoint presented no certificate.");
        }

        var expiryDate = expiry.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (expiry <= now)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"The certificate expired on {expiryDate}.");
        }

        if (errors != SslPolicyErrors.None)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"The certificate is not valid: {errors}.");
        }

        if (expiryThreshold > TimeSpan.Zero && expiry - now <= expiryThreshold)
        {
            return HealthCheckResult.Degraded($"{name}: The certificate expires on {expiryDate}.");
        }

        return null;
    }
}
