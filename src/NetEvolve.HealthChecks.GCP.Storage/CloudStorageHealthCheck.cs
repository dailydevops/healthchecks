namespace NetEvolve.HealthChecks.GCP.Storage;

using System.Threading;
using System.Threading.Tasks;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(CloudStorageOptions))]
internal sealed partial class CloudStorageHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        CloudStorageOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<StorageClient>()
            : _serviceProvider.GetRequiredKeyedService<StorageClient>(options.KeyedService);

        var (isTimelyResponse, _) = await client
            .GetBucketAsync(options.BucketName, cancellationToken: cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }
}
