namespace NetEvolve.HealthChecks.OpenSearch;

using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Threading.Tasks;
using global::OpenSearch.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(OpenSearchOptions))]
internal sealed partial class OpenSearchHealthCheck
{
    private readonly ConcurrentDictionary<string, OpenSearchClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        OpenSearchOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options, _serviceProvider);

        var commandTask = options.CommandAsync.Invoke(client, cancellationToken);

        var (isTimelyResponse, isResultValid) = await commandTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return !isResultValid
            ? HealthCheckUnhealthy(failureStatus, name, "Invalid command result.")
            : HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(OpenSearchClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var response = await client.PingAsync(ct: cancellationToken).ConfigureAwait(false);

        if (response.IsValid)
        {
            return true;
        }

        throw response.ApiCall.OriginalException
            ?? new HttpRequestException(
                $"The server answered with the HTTP status code {response.ApiCall.HttpStatusCode}."
            );
    }

    private OpenSearchClient GetClient(string name, OpenSearchOptions options, IServiceProvider serviceProvider)
    {
        if (options.Mode == OpenSearchClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<OpenSearchClient>()
                : serviceProvider.GetRequiredKeyedService<OpenSearchClient>(options.KeyedService);
        }

        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    private static OpenSearchClient CreateClient(OpenSearchOptions options)
    {
        var nodes = options.ConnectionStrings.Select(connectionString => new Uri(connectionString)).ToArray();

#pragma warning disable CA2000 // Dispose objects before losing scope
        var settings =
            nodes.Length == 1
                ? new ConnectionSettings(nodes[0])
                : new ConnectionSettings(new global::OpenSearch.Net.StaticConnectionPool(nodes));
#pragma warning restore CA2000 // Dispose objects before losing scope

        if (options.AllowInsecureCertificates)
        {
            _ = settings.ServerCertificateValidationCallback((_1, _2, _3, _4) => true);
        }

        if (options.Username is not null && options.Password is not null)
        {
            _ = settings.BasicAuthentication(options.Username, options.Password);
        }

        return new OpenSearchClient(settings);
    }
}
