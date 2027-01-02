namespace NetEvolve.HealthChecks.Tests.Integration.GCP.SecretManager;

using System;
using System.Threading.Tasks;
using Floci.Testcontainers.Gcp;
using global::Grpc.Core;
using Google.Api.Gax.ResourceNames;
using Google.Cloud.SecretManager.V1;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

public sealed class SecretManagerEmulator : IAsyncInitializer, IAsyncDisposable
{
    private readonly FlociGcpContainer _container = new FlociGcpBuilder(
        /*dockerimage*/"floci/floci-gcp:0.18.0"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    internal const string SecretId = "test-secret";

    public string ProjectId => _container.ProjectId;

    public SecretManagerServiceClient CreateClient() =>
        new SecretManagerServiceClientBuilder
        {
            Endpoint = _container.GetHostAndPort(),
            ChannelCredentials = ChannelCredentials.Insecure,
        }.Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        var secret = new Secret { Replication = new Replication { Automatic = new Replication.Types.Automatic() } };
        _ = await CreateClient().CreateSecretAsync(new ProjectName(ProjectId), SecretId, secret).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);
}
