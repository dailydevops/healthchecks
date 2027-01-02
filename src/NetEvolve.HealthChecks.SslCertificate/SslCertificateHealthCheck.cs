namespace NetEvolve.HealthChecks.SslCertificate;

using System;
using System.Globalization;
using System.Linq;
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
        CertificateResult certificate;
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
            options.ExpiryThreshold,
            certificate.ChainStatus
        ) ?? HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<CertificateResult> ReadCertificateAsync(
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
            var authentication = CreateAuthenticationOptions(options, result);

            try
            {
                await stream.AuthenticateAsClientAsync(authentication, cancellationToken).ConfigureAwait(false);
            }
            catch (AuthenticationException) when (result.Errors != SslPolicyErrors.None)
            {
                // The platform rejected the certificate. The errors are recorded and reported by the caller.
            }
        }

        return result;
    }

    internal static SslClientAuthenticationOptions CreateAuthenticationOptions(
        SslCertificateOptions options,
        CertificateResult result
    ) =>
        new()
        {
            TargetHost = options.Host,
            // A policy replaces the revocation mode of the connection with its own one.
            CertificateChainPolicy = options.ChainPolicy,
            CertificateRevocationCheckMode = options.CheckCertificateRevocation
                ? X509RevocationMode.Online
                : X509RevocationMode.NoCheck,
            // The callback belongs to this connection only. It records what the platform found and returns
            // the verdict of the platform unchanged, so it never accepts a certificate that the platform rejects.
            RemoteCertificateValidationCallback = (_, remoteCertificate, chain, policyErrors) =>
            {
                result.Errors = policyErrors;
                result.ChainStatus = chain?.ChainStatus.Aggregate(X509ChainStatusFlags.NoError, (flags, status) =>
                    flags | status.Status
                ) ?? X509ChainStatusFlags.NoError;
                if (remoteCertificate is X509Certificate2 x509)
                {
                    result.ExpiresOn = new DateTimeOffset(x509.NotAfter.ToUniversalTime(), TimeSpan.Zero);
                }

                return policyErrors == SslPolicyErrors.None;
            },
        };

    // The callback of the handshake writes to it.
    internal sealed class CertificateResult
    {
        public SslPolicyErrors Errors { get; set; }

        public X509ChainStatusFlags ChainStatus { get; set; }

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
        TimeSpan expiryThreshold,
        X509ChainStatusFlags chainStatus = X509ChainStatusFlags.NoError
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

        if (chainStatus.HasFlag(X509ChainStatusFlags.Revoked))
        {
            return HealthCheckUnhealthy(failureStatus, name, "The certificate is revoked.");
        }

        if (errors == SslPolicyErrors.RemoteCertificateChainErrors && IsRevocationUnknownOnly(chainStatus))
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                "The revocation status of the certificate cannot be checked."
            );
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

    private static bool IsRevocationUnknownOnly(X509ChainStatusFlags chainStatus)
    {
        const X509ChainStatusFlags unknown =
            X509ChainStatusFlags.RevocationStatusUnknown | X509ChainStatusFlags.OfflineRevocation;

        return chainStatus != X509ChainStatusFlags.NoError && (chainStatus & ~unknown) == X509ChainStatusFlags.NoError;
    }
}
