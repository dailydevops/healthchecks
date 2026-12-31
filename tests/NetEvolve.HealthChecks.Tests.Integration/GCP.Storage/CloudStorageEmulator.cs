namespace NetEvolve.HealthChecks.Tests.Integration.GCP.Storage;

using System;
using System.Threading.Tasks;
using Floci.Testcontainers.Gcp;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

public sealed class CloudStorageEmulator : IAsyncInitializer, IAsyncDisposable
{
    private readonly FlociGcpContainer _container = new FlociGcpBuilder(
        /*dockerimage*/"floci/floci-gcp:0.18.0"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    internal const string BucketName = "test-bucket";

    public StorageClient CreateClient() =>
        new StorageClientBuilder
        {
            BaseUri = $"{_container.GetEndpoint()}/storage/v1/",
            UnauthenticatedAccess = true,
        }.Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        using var client = CreateClient();
        _ = await client.CreateBucketAsync(_container.ProjectId, BucketName).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);
}
