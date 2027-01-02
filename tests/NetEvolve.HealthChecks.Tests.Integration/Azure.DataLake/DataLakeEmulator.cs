namespace NetEvolve.HealthChecks.Tests.Integration.Azure.DataLake;

using System;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading.Tasks;
using Floci.Testcontainers.Az;
using global::Azure.Core.Pipeline;
using global::Azure.Storage.Files.DataLake;
using global::Azure.Storage.Sas;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

// Azurite does not serve the Data Lake Storage Gen2 endpoint, floci-az does.
public sealed class DataLakeEmulator : IAsyncInitializer, IAsyncDisposable
{
    private readonly FlociAzContainer _container = new FlociAzBuilder(
        /*dockerimage*/"floci/floci-az:0.21.0"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    // The name never resolves, so a client without the transport of this class cannot reach a real service.
    private const string HostSuffix = "emulator.invalid";

    private SocketsHttpHandler? _handler;

    public string AccountName => _container.AccountName;

    public string AccountKey => _container.AccountKey;

    public Uri AccountSasUri { get; private set; } = default!;

    // The emulator serves the Data Lake endpoint only on a host name `{account}.dfs.{suffix}`.
    public string ConnectionString =>
        $"DefaultEndpointsProtocol=http;AccountName={AccountName};AccountKey={AccountKey};EndpointSuffix={HostSuffix}";

    public Uri ServiceEndpoint => new Uri($"http://{AccountName}.dfs.{HostSuffix}");

    internal void Configure(DataLakeClientOptions options) => options.Transport = new HttpClientTransport(_handler!);

    internal DataLakeServiceClient CreateClient()
    {
        var options = new DataLakeClientOptions();
        Configure(options);

        return new DataLakeServiceClient(ConnectionString, options);
    }

    public async ValueTask DisposeAsync()
    {
        _handler?.Dispose();
        await _container.DisposeAsync().ConfigureAwait(false);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        _handler = CreateHandler(new Uri(_container.GetEndpoint()));

        var serviceClient = CreateClient();
        _ = await serviceClient.CreateFileSystemAsync("test").ConfigureAwait(false);

        AccountSasUri = serviceClient.GenerateAccountSasUri(
            AccountSasPermissions.All,
            DateTimeOffset.UtcNow.AddDays(1),
            AccountSasResourceTypes.All
        );
    }

    // Every connection goes to the container, whatever the host name of the request is.
    private static SocketsHttpHandler CreateHandler(Uri endpoint) =>
        new SocketsHttpHandler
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
        };
}
