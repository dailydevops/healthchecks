namespace NetEvolve.HealthChecks.CouchDb;

using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using CouchDB.Driver;
using CouchDB.Driver.Options;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(CouchDbOptions))]
internal sealed partial class CouchDbHealthCheck : IDisposable, IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, CouchClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        CouchDbOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        var (isTimelyResponse, result) = await options
            .CommandAsync.Invoke(client, options.DatabaseName!, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"CouchDB health check '{name}' failed.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(
        ICouchClient client,
        string databaseName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        return await client.ExistsAsync(databaseName, cancellationToken).ConfigureAwait(false);
    }

    internal static CouchClient CreateClient(string connectionString)
    {
        var endpoint = new UriBuilder(connectionString);

        // The client ignores credentials in the URI, they have to be passed separately.
        if (endpoint.UserName.Length != 0)
        {
            var credentials = new BasicCredentials(
                Uri.UnescapeDataString(endpoint.UserName),
                Uri.UnescapeDataString(endpoint.Password)
            );
            endpoint.UserName = string.Empty;
            endpoint.Password = string.Empty;

            return new CouchClient(endpoint.Uri.AbsoluteUri, credentials);
        }

        // The client requires credentials, so placeholders are passed and never sent. It disposes the HttpClient.
#pragma warning disable CA2000 // Dispose objects before losing scope
        var httpClient = new HttpClient(new AnonymousHandler());
#pragma warning restore CA2000

        return new CouchClient(
            endpoint.Uri.AbsoluteUri,
            new BasicCredentials(string.Empty, string.Empty),
            new CouchClientOptions { HttpClient = httpClient }
        );
    }

    private sealed class AnonymousHandler : DelegatingHandler
    {
#pragma warning disable CA2000 // The base class disposes the inner handler
        public AnonymousHandler()
            : base(new SocketsHttpHandler()) { }
#pragma warning restore CA2000

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            request.Headers.Authorization = null;

            return base.SendAsync(request, cancellationToken);
        }
    }

    private CouchClient GetClient(string name, CouchDbOptions options)
    {
        // GetOrAdd alone can run the factory concurrently and would leak the surplus client.
        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options.ConnectionString!), options);
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var client in _clients.Values)
        {
            await client.DisposeAsync().ConfigureAwait(false);
        }

        _clients.Clear();
    }

    // Required, because a synchronously disposed service provider rejects services which are only asynchronously disposable.
    void IDisposable.Dispose()
    {
        var disposal = DisposeAsync();

        if (!disposal.IsCompleted)
        {
#pragma warning disable VSTHRD002 // IDisposable offers no asynchronous alternative
            disposal.AsTask().GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }
    }
}
