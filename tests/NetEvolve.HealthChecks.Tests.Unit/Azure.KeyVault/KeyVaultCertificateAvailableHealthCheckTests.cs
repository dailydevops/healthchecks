namespace NetEvolve.HealthChecks.Tests.Unit.Azure.KeyVault;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using global::Azure.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.KeyVault;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup("Azure.KeyVault")]
public sealed class KeyVaultCertificateAvailableHealthCheckTests
{
    [Test]
    public async Task CheckHealthAsync_WhenConnectionIsRefused_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var endpoint = new RefusedEndpoint();
        var credential = DelegatedTokenCredential.Create((_, _) => new AccessToken("test", DateTimeOffset.MaxValue));

        // Act
        var entry = await HealthCheckRunner.RunAsync(
            healthChecks =>
                healthChecks
                    .AddKeyVaultCertificateAvailability("Test", options =>
                    {
                        options.Mode = KeyVaultClientCreationMode.DefaultAzureCredentials;
                        options.VaultUri = new Uri($"https://127.0.0.1:{endpoint.Port}");
                        options.ConfigureClientOptions = clientOptions => clientOptions.Retry.MaxRetries = 0;
                        options.Timeout = 10_000;
                    })
                    .Services.AddSingleton(credential),
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsTypeOf<RequestFailedException>();
        }
    }
}
