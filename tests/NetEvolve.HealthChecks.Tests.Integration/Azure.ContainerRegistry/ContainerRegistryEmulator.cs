namespace NetEvolve.HealthChecks.Tests.Integration.Azure.ContainerRegistry;

using System;
using System.Net.Http;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Floci.Testcontainers.Az;
using global::Azure.Containers.ContainerRegistry;
using global::Azure.Core;
using global::Azure.Core.Pipeline;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

// The emulator starts a `registry:2` container for the repositories, so it needs the Docker socket.
public sealed class ContainerRegistryEmulator : IAsyncInitializer, IAsyncDisposable
{
    private const string RegistryName = "healthchecks";

    internal const string ServiceUri = $"https://{RegistryName}.azurecr.io";

    // The emulator answers `404 NAME_UNKNOWN` for a registry that was not created.
    internal const string UnknownServiceUri = "https://unknownregistry.azurecr.io";

    private readonly FlociAzContainer _container = new FlociAzBuilder(
        /*dockerimage*/"floci/floci-az:0.21.0"
    )
        .WithTls()
        .WithLogger(NullLogger.Instance)
        .Build();

    private X509Certificate2? _certificate;
    private SocketsHttpHandler? _handler;

    // The emulator issues the registry tokens itself and does not verify this token.
    internal static TokenCredential Credential { get; } =
        DelegatedTokenCredential.Create((_, _) => new AccessToken("test", DateTimeOffset.MaxValue));

    internal void Configure(ContainerRegistryClientOptions options) =>
        options.Transport = new HttpClientTransport(_handler!);

    internal ContainerRegistryClient CreateClient()
    {
        var options = new ContainerRegistryClientOptions();
        Configure(options);

        return new ContainerRegistryClient(new Uri(ServiceUri), Credential, options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        _certificate = X509Certificate2.CreateFromPem(await _container.GetTlsCertificateAsync().ConfigureAwait(false));
        _handler = CreateHandler(new Uri(_container.GetHttpsEndpoint()), _certificate);

        using var httpClient = new HttpClient();
        var resourceGroup =
            $"{_container.GetEndpoint()}/subscriptions/{_container.SubscriptionId}/resourcegroups/healthchecks";

        using var groupContent = new StringContent("""{"location":"westeurope"}""", Encoding.UTF8, "application/json");
        using var groupResponse = await httpClient
            .PutAsync(new Uri($"{resourceGroup}?api-version=2021-04-01"), groupContent)
            .ConfigureAwait(false);
        _ = groupResponse.EnsureSuccessStatusCode();

        using var registryContent = new StringContent(
            """{"location":"westeurope","sku":{"name":"Basic"}}""",
            Encoding.UTF8,
            "application/json"
        );
        using var registryResponse = await httpClient
            .PutAsync(
                new Uri(
                    $"{resourceGroup}/providers/Microsoft.ContainerRegistry/registries/{RegistryName}?api-version=2023-07-01"
                ),
                registryContent
            )
            .ConfigureAwait(false);
        _ = registryResponse.EnsureSuccessStatusCode();
    }

    public async ValueTask DisposeAsync()
    {
        _handler?.Dispose();
        _certificate?.Dispose();
        await _container.DisposeAsync().ConfigureAwait(false);
    }

    // The emulator selects the registry by the host name `{registry}.azurecr.io`. Every connection goes to the
    // container, and the certificate of the emulator is the only trusted root.
    private static SocketsHttpHandler CreateHandler(Uri endpoint, X509Certificate2 certificate)
    {
        var chainPolicy = new X509ChainPolicy
        {
            RevocationMode = X509RevocationMode.NoCheck,
            TrustMode = X509ChainTrustMode.CustomRootTrust,
        };
        _ = chainPolicy.CustomTrustStore.Add(certificate);

        return new SocketsHttpHandler
        {
            ConnectCallback = async (_, cancellationToken) =>
            {
                var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(endpoint.Host, endpoint.Port, cancellationToken).ConfigureAwait(false);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            },
            SslOptions = new SslClientAuthenticationOptions { CertificateChainPolicy = chainPolicy },
        };
    }
}
