namespace NetEvolve.HealthChecks.GCP.ArtifactRegistry;

using System.Threading;
using System.Threading.Tasks;
using Google.Cloud.ArtifactRegistry.V1;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ArtifactRegistryOptions))]
internal sealed partial class ArtifactRegistryHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        ArtifactRegistryOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ArtifactRegistryClient>()
            : _serviceProvider.GetRequiredKeyedService<ArtifactRegistryClient>(options.KeyedService);

        var (isTimelyResponse, _) = await client
            .GetRepositoryAsync(
                new RepositoryName(options.ProjectId, options.Location, options.RepositoryId),
                cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }
}
