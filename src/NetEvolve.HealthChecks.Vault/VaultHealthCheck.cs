namespace NetEvolve.HealthChecks.Vault;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;
using VaultSharp;
using VaultHealthStatus = VaultSharp.V1.SystemBackend.HealthStatus;

[ConfigurableHealthCheck(typeof(VaultOptions), acceptDefaultConfiguration: true)]
internal sealed partial class VaultHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        VaultOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<IVaultClient>()
            : _serviceProvider.GetRequiredKeyedService<IVaultClient>(options.KeyedService);

        var (isTimelyResponse, (status, loginException)) = await GetHealthStatusAsync(client)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (loginException is not null)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The login failed.", loginException);
        }

        if (!status!.Initialized || status.Sealed)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The server is sealed or not initialized.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<(VaultHealthStatus? Status, Exception? LoginException)> GetHealthStatusAsync(
        IVaultClient client
    )
    {
        try
        {
            // Completes immediately after the first successful login, and without an authentication method.
            await client.V1.Auth.PerformImmediateLogin().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // The client keeps the result of a failed login and would never try again.
            client.V1.Auth.ResetVaultToken();

            return (null, ex);
        }

        // The status codes keep the client from throwing, so that a sealed server is reported as such.
        var status = await client
            .V1.System.GetHealthStatusAsync(
                standbyOk: true,
                standbyStatusCode: 200,
                sealedStatusCode: 200,
                uninitializedStatusCode: 200
            )
            .ConfigureAwait(false);

        return (status, null);
    }
}
