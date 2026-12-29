namespace NetEvolve.HealthChecks.Azure.Blobs;

using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(BlobContainerAvailableOptions))]
internal sealed partial class BlobContainerAvailableHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        BlobContainerAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clientCreation = _serviceProvider.GetRequiredService<ClientCreation>();
        var blobClient = clientCreation.GetBlobServiceClient(name, options, _serviceProvider);
        var container = blobClient.GetBlobContainerClient(options.ContainerName);

        try
        {
            var (isTimelyResponse, _) = await container
                .GetPropertiesAsync(cancellationToken: cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            return HealthCheckState(isTimelyResponse, name);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Container `{options.ContainerName}` does not exist.");
        }
    }
}
