namespace NetEvolve.HealthChecks.OCI.ContainerRegistry;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.ArtifactsService;
using Oci.ArtifactsService.Models;
using Oci.ArtifactsService.Requests;
using Oci.Common.Retry;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ContainerRegistryOptions))]
internal sealed partial class ContainerRegistryHealthCheck
{
    // One request per check. The client forwards the cancellation token only if a retry configuration is set.
    private static readonly RetryConfiguration _noRetry = new RetryConfiguration { MaxAttempts = 0 };

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        ContainerRegistryOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ArtifactsClient>()
            : _serviceProvider.GetRequiredKeyedService<ArtifactsClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .GetContainerRepository(
                new GetContainerRepositoryRequest { RepositoryId = options.RepositoryId },
                _noRetry,
                cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        var state = response.ContainerRepository.LifecycleState;
        if (state is not ContainerRepository.LifecycleStateEnum.Available)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected repository state: {state}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
