namespace NetEvolve.HealthChecks.Elasticsearch;

using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Threading.Tasks;
using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ElasticsearchOptions))]
internal sealed partial class ElasticsearchHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, ElasticsearchClient> _clients = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposedValue;

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus failureStatus,
        ElasticsearchOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options, _serviceProvider);

        var commandTask = ExecuteCommandAsync(client, options, cancellationToken);

        try
        {
            var (isTimelyResponse, isResultValid) = await commandTask
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            return !isResultValid
                ? HealthCheckUnhealthy(failureStatus, name, "Invalid command result.")
                : HealthCheckState(isTimelyResponse, name);
        }
        catch (UnsupportedProductException)
        {
            // The client keeps this result and never contacts the server again, so the next check needs a new one.
            // Clients of the service provider are not part of the cache.
            if (_clients.TryRemove(KeyValuePair.Create(name, client)))
            {
                client.ElasticsearchClientSettings.Dispose();
            }

            throw;
        }
    }

    private static async Task<bool> ExecuteCommandAsync(
        ElasticsearchClient client,
        ElasticsearchOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The request timeout limits all attempts of a call together, so a node that never answers prevents the
        // failover. The client marks that node as dead, therefore the next call starts with another one.
        var remainingCalls =
            options.Mode == ElasticsearchClientCreationMode.UsernameAndPassword ? options.ConnectionStrings.Count : 1;

        while (true)
        {
            try
            {
                return await options.CommandAsync.Invoke(client, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (--remainingCalls > 0 && IsTimeout(ex))
            {
                // Try the next node.
            }
        }
    }

    private static bool IsTimeout(Exception exception) =>
        exception
            is OperationCanceledException
                or TransportException { FailureReason: PipelineFailure.MaxTimeoutReached };

    internal static async Task<bool> DefaultCommandAsync(
        ElasticsearchClient client,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var response = await client.PingAsync(cancellationToken).ConfigureAwait(false);

        // The client accepts a 404 answer as valid, because it stands for a missing document in other requests.
        if (response.IsValidResponse && response.ApiCallDetails.HasSuccessfulStatusCode)
        {
            return true;
        }

        throw response.ApiCallDetails.OriginalException
            ?? new HttpRequestException(
                $"The server answered with the HTTP status code {response.ApiCallDetails.HttpStatusCode}."
            );
    }

    private ElasticsearchClient GetClient(string name, ElasticsearchOptions options, IServiceProvider serviceProvider)
    {
        if (options.Mode == ElasticsearchClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<ElasticsearchClient>()
                : serviceProvider.GetRequiredKeyedService<ElasticsearchClient>(options.KeyedService);
        }

        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    private static ElasticsearchClient CreateClient(ElasticsearchOptions options)
    {
        var nodes = options.ConnectionStrings.Select(connectionString => new Uri(connectionString)).ToArray();

#pragma warning disable CA2000 // Dispose objects before losing scope
        var settings =
            options.ConnectionStrings.Count == 1
                ? new ElasticsearchClientSettings(nodes[0])
                : new ElasticsearchClientSettings(new StaticNodePool(nodes));
#pragma warning restore CA2000 // Dispose objects before losing scope

        _ = settings.RequestTimeout(GetRequestTimeout(options.Timeout));

        if (options.AllowInsecureCertificates)
        {
            _ = settings.ServerCertificateValidationCallback(CertificateValidations.AllowAll);
        }

        if (options.Username is not null && options.Password is not null)
        {
            _ = settings.Authentication(new BasicAuthentication(options.Username, options.Password));
        }

        return new ElasticsearchClient(settings);
    }

    // The margin lets a slow server still be reported as degraded. The upper limit is the default of the client.
    private static TimeSpan GetRequestTimeout(int timeout) =>
        timeout == Timeout.Infinite
            ? TimeSpan.FromMinutes(1)
            : TimeSpan.FromMilliseconds(Math.Min(timeout + 3_000L, 600_000L));

    [SuppressMessage(
        "Blocker Code Smell",
        "S2953:Methods named \"Dispose\" should implement \"IDisposable.Dispose\"",
        Justification = "As designed."
    )]
    private void Dispose(bool disposing)
    {
        if (!_disposedValue)
        {
            if (disposing)
            {
                foreach (var client in _clients.Values)
                {
                    client.ElasticsearchClientSettings.Dispose();
                }

                _clients.Clear();
            }
            _disposedValue = true;
        }
    }

    void IDisposable.Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
