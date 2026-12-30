namespace NetEvolve.HealthChecks.OCI.KeyManagement;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.KeymanagementService;
using Oci.KeymanagementService.Models;
using Oci.KeymanagementService.Requests;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KeyManagementOptions))]
internal sealed partial class KeyManagementHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KeyManagementOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<KmsManagementClient>()
            : _serviceProvider.GetRequiredKeyedService<KmsManagementClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .GetKey(new GetKeyRequest { KeyId = options.KeyId }, cancellationToken: cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        var state = response.Key.LifecycleState;
        if (state is not (Key.LifecycleStateEnum.Enabled or Key.LifecycleStateEnum.Updating))
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected key state: {state}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
