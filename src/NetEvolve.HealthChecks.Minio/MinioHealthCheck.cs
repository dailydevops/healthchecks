namespace NetEvolve.HealthChecks.Minio;

using System;
using System.Threading.Tasks;
using global::Minio;
using global::Minio.DataModel.Args;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(MinioOptions))]
internal sealed partial class MinioHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        MinioOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<IMinioClient>()
            : _serviceProvider.GetRequiredKeyedService<IMinioClient>(options.KeyedService);

        var commandTask = options.CommandAsync.Invoke(client, options.BucketName!, cancellationToken);

        var (isTimelyResponse, result) = await commandTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The Minio command did not return a valid result.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(
        IMinioClient client,
        string bucketName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var bucketExistsArgs = new BucketExistsArgs().WithBucket(bucketName);
        try
        {
            return await client.BucketExistsAsync(bucketExistsArgs, cancellationToken).ConfigureAwait(false);
        }
        catch (NullReferenceException ex)
        {
            // The client throws null for an error status without a body that it does not know, for example 503.
            throw new InvalidOperationException(
                "The server answered the bucket request with an unexpected HTTP status.",
                ex
            );
        }
    }
}
