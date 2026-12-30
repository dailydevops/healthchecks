namespace NetEvolve.HealthChecks.OCI.Secrets;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.Common.Retry;
using Oci.VaultService;
using Oci.VaultService.Models;
using Oci.VaultService.Requests;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SecretsOptions))]
internal sealed partial class SecretsHealthCheck
{
    // One request per check. The client forwards the cancellation token only if a retry configuration is set.
    private static readonly RetryConfiguration _noRetry = new RetryConfiguration { MaxAttempts = 0 };

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SecretsOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<VaultsClient>()
            : _serviceProvider.GetRequiredKeyedService<VaultsClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .GetSecret(new GetSecretRequest { SecretId = options.SecretId }, _noRetry, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        var state = response.Secret.LifecycleState;
        if (state is not (Secret.LifecycleStateEnum.Active or Secret.LifecycleStateEnum.Updating))
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected secret state: {state}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
