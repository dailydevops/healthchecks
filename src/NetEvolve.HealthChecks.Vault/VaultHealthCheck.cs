namespace NetEvolve.HealthChecks.Vault;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;
using VaultSharp;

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

        // The status codes keep the client from throwing, so that a sealed server is reported as such.
        var (isTimelyResponse, status) = await client
            .V1.System.GetHealthStatusAsync(
                standbyOk: true,
                standbyStatusCode: 200,
                sealedStatusCode: 200,
                uninitializedStatusCode: 200
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!status.Initialized || status.Sealed)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The server is sealed or not initialized.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
