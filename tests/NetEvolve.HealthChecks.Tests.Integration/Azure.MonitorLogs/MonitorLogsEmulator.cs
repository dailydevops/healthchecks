namespace NetEvolve.HealthChecks.Tests.Integration.Azure.MonitorLogs;

using System;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Floci.Testcontainers.Az;
using global::Azure.Core;
using global::Azure.Core.Pipeline;
using global::Azure.Monitor.Query.Logs;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

// The client sends a token, which it only does over HTTPS. The emulator therefore runs with TLS.
public sealed class MonitorLogsEmulator : IAsyncInitializer, IAsyncDisposable
{
    // The emulator answers `404 WorkspaceNotFoundError` for a workspace that was not created.
    internal const string UnknownWorkspaceId = "11111111-1111-1111-1111-111111111111";

    private readonly FlociAzContainer _container = new FlociAzBuilder(
        /*dockerimage*/"floci/floci-az:0.21.0"
    )
        .WithTls()
        .WithLogger(NullLogger.Instance)
        .Build();

    private X509Certificate2? _certificate;
    private SocketsHttpHandler? _handler;

    // The emulator does not verify the token.
    internal static TokenCredential Credential { get; } =
        DelegatedTokenCredential.Create((_, _) => new AccessToken("test", DateTimeOffset.MaxValue));

    internal Uri ServiceUri => new Uri(_container.GetHttpsEndpoint());

    internal string WorkspaceId { get; private set; } = default!;

    internal void Configure(LogsQueryClientOptions options) => options.Transport = new HttpClientTransport(_handler!);

    internal LogsQueryClient CreateClient()
    {
        var options = new LogsQueryClientOptions();
        Configure(options);

        return new LogsQueryClient(ServiceUri, Credential, options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        _certificate = X509Certificate2.CreateFromPem(await _container.GetTlsCertificateAsync().ConfigureAwait(false));
        _handler = CreateHandler(_certificate);

        using var httpClient = new HttpClient();
        var resourceGroup =
            $"{_container.GetEndpoint()}/subscriptions/{_container.SubscriptionId}/resourcegroups/healthchecks";

        using var groupContent = new StringContent("""{"location":"westeurope"}""", Encoding.UTF8, "application/json");
        using var groupResponse = await httpClient
            .PutAsync(new Uri($"{resourceGroup}?api-version=2021-04-01"), groupContent)
            .ConfigureAwait(false);
        _ = groupResponse.EnsureSuccessStatusCode();

        using var workspaceContent = new StringContent(
            """{"location":"westeurope","properties":{}}""",
            Encoding.UTF8,
            "application/json"
        );
        using var workspaceResponse = await httpClient
            .PutAsync(
                new Uri(
                    $"{resourceGroup}/providers/Microsoft.OperationalInsights/workspaces/healthchecks?api-version=2023-09-01"
                ),
                workspaceContent
            )
            .ConfigureAwait(false);
        _ = workspaceResponse.EnsureSuccessStatusCode();

        using var workspace = JsonDocument.Parse(
            await workspaceResponse.Content.ReadAsStringAsync().ConfigureAwait(false)
        );
        WorkspaceId = workspace.RootElement.GetProperty("properties").GetProperty("customerId").GetString()!;
    }

    public async ValueTask DisposeAsync()
    {
        _handler?.Dispose();
        _certificate?.Dispose();
        await _container.DisposeAsync().ConfigureAwait(false);
    }

    // The certificate of the emulator is the only trusted root.
    private static SocketsHttpHandler CreateHandler(X509Certificate2 certificate)
    {
        var chainPolicy = new X509ChainPolicy
        {
            RevocationMode = X509RevocationMode.NoCheck,
            TrustMode = X509ChainTrustMode.CustomRootTrust,
        };
        _ = chainPolicy.CustomTrustStore.Add(certificate);

        return new SocketsHttpHandler
        {
            SslOptions = new SslClientAuthenticationOptions { CertificateChainPolicy = chainPolicy },
        };
    }
}
