namespace NetEvolve.HealthChecks.AWS.CertificateManager;

using System;
using System.Collections.Concurrent;
using System.Globalization;
using Amazon.CertificateManager;
using Amazon.CertificateManager.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(CertificateManagerOptions))]
internal sealed partial class CertificateManagerHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonCertificateManagerClient> _clients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        CertificateManagerOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);
        try
        {
            var (isTimelyResponse, response) = await client
                .DescribeCertificateAsync(
                    new DescribeCertificateRequest { CertificateArn = options.CertificateArn },
                    cancellationToken
                )
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            var timeProvider = (TimeProvider?)_serviceProvider.GetService(typeof(TimeProvider)) ?? TimeProvider.System;
            // The SDK returns the date as DateTime in UTC.
            DateTimeOffset? expiresOn = response.Certificate.NotAfter?.ToUniversalTime();

            return Evaluate(
                name,
                failureStatus,
                response.Certificate.Status?.Value,
                expiresOn,
                timeProvider.GetUtcNow(),
                options.ExpiryThreshold
            ) ?? HealthCheckState(isTimelyResponse, name);
        }
        catch (ResourceNotFoundException)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The certificate does not exist.");
        }
    }

    /// <summary>
    /// Returns the result for a certificate that is not issued, has expired or expires soon, otherwise <see langword="null"/>.
    /// </summary>
    internal static HealthCheckResult? Evaluate(
        string name,
        HealthStatus failureStatus,
        string? status,
        DateTimeOffset? expiresOn,
        DateTimeOffset now,
        TimeSpan expiryThreshold
    )
    {
        if (!string.Equals(status, CertificateStatus.ISSUED.Value, StringComparison.Ordinal))
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected certificate status: {status}.");
        }

        if (expiresOn is not { } expiry)
        {
            return null;
        }

        var date = expiry.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (expiry <= now)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"The certificate expired on {date}.");
        }

        return expiry - now <= expiryThreshold
            ? HealthCheckResult.Degraded($"{name}: The certificate expires on {date}.")
            : null;
    }

    private AmazonCertificateManagerClient GetClient(string name, CertificateManagerOptions options)
    {
        // GetOrAdd alone can run the factory concurrently and would leak the surplus client.
        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    void IDisposable.Dispose()
    {
        foreach (var client in _clients.Values)
        {
            client.Dispose();
        }

        _clients.Clear();
    }

    private static AmazonCertificateManagerClient CreateClient(CertificateManagerOptions options)
    {
        var config = new AmazonCertificateManagerConfig();
        // Both properties reset each other, even if the assigned value is null.
        if (!string.IsNullOrWhiteSpace(options.ServiceUrl))
        {
            config.ServiceURL = options.ServiceUrl;
            config.AuthenticationRegion = options.RegionEndpoint?.SystemName;
        }
        else
        {
            config.RegionEndpoint = options.RegionEndpoint;
        }

        var credentials = options.GetCredentials();

        return credentials is null
            ? new AmazonCertificateManagerClient(config)
            : new AmazonCertificateManagerClient(credentials, config);
    }
}
