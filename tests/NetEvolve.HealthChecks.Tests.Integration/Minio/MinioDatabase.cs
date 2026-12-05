namespace NetEvolve.HealthChecks.Tests.Integration.Minio;

using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using global::Minio;
using global::Minio.DataModel.Args;
using Microsoft.Extensions.Logging.Abstractions;

public sealed class MinioDatabase : IAsyncInitializer, IAsyncDisposable
{
    internal const string BucketName = "test-bucket";

    private const ushort MinioPort = 9000;
    private const string AccessKey = "minioadmin";
    private const string SecretKey = "minioadmin";

    private readonly IContainer _container = new ContainerBuilder(
        /*dockerimage*/"chainguard/minio:latest"
    )
        .WithPortBinding(MinioPort, true)
        .WithCommand("server", "/data")
        .WithEnvironment("MINIO_ROOT_USER", AccessKey)
        .WithEnvironment("MINIO_ROOT_PASSWORD", SecretKey)
        .WithLogger(NullLogger.Instance)
        .WithWaitStrategy(
            Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request =>
                    request.ForPath("/minio/health/ready").ForPort(MinioPort)
                )
        )
        .Build();
    private IMinioClient? _client;

#pragma warning disable CA2000 // Dispose objects before losing scope
#pragma warning disable S4275 // Getter does not access the expected field; a new client is intentionally created on each call
    internal IMinioClient Client =>
        new MinioClient()
            .WithEndpoint(_container.Hostname, _container.GetMappedPublicPort(MinioPort))
            .WithCredentials(AccessKey, SecretKey)
            .WithSSL(false)
            .Build();
#pragma warning restore S4275
#pragma warning restore CA2000 // Dispose objects before losing scope

    public async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        await _container.DisposeAsync().ConfigureAwait(false);
    }

#pragma warning disable CA2000 // MinioClient lifetime managed by class, disposed in DisposeAsync
    public async Task InitializeAsync()
    {
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;

        await _container.StartAsync(cancellationToken).ConfigureAwait(false);

        // Create Minio client
        _client = Client;

        // Create a test bucket
        var makeBucketArgs = new MakeBucketArgs().WithBucket(BucketName);
        await _client.MakeBucketAsync(makeBucketArgs, cancellationToken).ConfigureAwait(false);
    }
#pragma warning restore CA2000
}
