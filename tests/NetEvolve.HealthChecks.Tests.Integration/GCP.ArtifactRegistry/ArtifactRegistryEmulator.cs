namespace NetEvolve.HealthChecks.Tests.Integration.GCP.ArtifactRegistry;

using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Floci.Testcontainers.Gcp;
using global::Grpc.Core;
using Google.Api.Gax.Grpc.Rest;
using Google.Cloud.ArtifactRegistry.V1;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

public sealed class ArtifactRegistryEmulator : IAsyncInitializer, IAsyncDisposable
{
    private readonly FlociGcpContainer _container = new FlociGcpBuilder(
        /*dockerimage*/"floci/floci-gcp:0.18.0"
    )
        // Without the mock the emulator starts a registry container for images, which needs the Docker socket.
        .WithEnvironment("FLOCI_GCP_SERVICES_ARTIFACTREGISTRY_MOCK", "true")
        .WithLogger(NullLogger.Instance)
        .Build();

    internal const string Location = "us-central1";
    internal const string RepositoryId = "test-repository";

    public string ProjectId => _container.ProjectId;

    // The emulator serves this API over REST only, so the client must not use gRPC.
    public ArtifactRegistryClient CreateClient() =>
        new ArtifactRegistryClientBuilder
        {
            Endpoint = _container.GetEndpoint(),
            ChannelCredentials = ChannelCredentials.Insecure,
            GrpcAdapter = RestGrpcAdapter.Default,
        }.Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        using var httpClient = new HttpClient();
        using var content = new StringContent("""{"format":"DOCKER"}""", Encoding.UTF8, "application/json");
        using var response = await httpClient
            .PostAsync(
                new Uri(
                    $"{_container.GetEndpoint()}/v1/projects/{ProjectId}/locations/{Location}/repositories?repositoryId={RepositoryId}"
                ),
                content
            )
            .ConfigureAwait(false);
        _ = response.EnsureSuccessStatusCode();
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);
}
