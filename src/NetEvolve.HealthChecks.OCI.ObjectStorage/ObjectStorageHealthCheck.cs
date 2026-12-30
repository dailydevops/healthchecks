namespace NetEvolve.HealthChecks.OCI.ObjectStorage;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.ObjectstorageService;
using Oci.ObjectstorageService.Requests;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ObjectStorageOptions))]
internal sealed partial class ObjectStorageHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        ObjectStorageOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ObjectStorageClient>()
            : _serviceProvider.GetRequiredKeyedService<ObjectStorageClient>(options.KeyedService);

        var (isTimelyResponse, _) = await client
            .GetBucket(
                new GetBucketRequest { NamespaceName = options.NamespaceName, BucketName = options.BucketName },
                cancellationToken: cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }
}
