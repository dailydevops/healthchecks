namespace NetEvolve.HealthChecks.ArangoDb;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using ArangoDBNetStandard;
using ArangoDBNetStandard.CursorApi.Models;
using ArangoDBNetStandard.Transport.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ArangoDbOptions), acceptDefaultConfiguration: true)]
internal sealed partial class ArangoDbHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, ArangoDBClient> _arangoDbClients = new(
        StringComparer.OrdinalIgnoreCase
    );
    private bool _disposedValue;

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        ArangoDbOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options, _serviceProvider);

        var commandTask = options.CommandAsync.Invoke(client, cancellationToken);

        var (isTimelyResponse, isResultValid) = await commandTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isResultValid)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The command did not return a valid result.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(ArangoDBClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cursor = await client
            .Cursor.PostCursorAsync<int>(new PostCursorBody { Query = "RETURN 1" }, null, cancellationToken)
            .ConfigureAwait(false);

        return cursor?.Result?.Any() == true;
    }

    private ArangoDBClient GetClient(string name, ArangoDbOptions options, IServiceProvider serviceProvider)
    {
        if (options.Mode == ArangoDbClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<ArangoDBClient>()
                : serviceProvider.GetRequiredKeyedService<ArangoDBClient>(options.KeyedService);
        }

        lock (_arangoDbClients)
        {
            return _arangoDbClients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    private static ArangoDBClient CreateClient(ArangoDbOptions options)
    {
        var addressUri = new Uri(options.TransportAddress!);

        // The password can be empty, the validation only rejects a username without any password.
        var transport = !string.IsNullOrWhiteSpace(options.Username)
            ? HttpApiTransport.UsingBasicAuth(addressUri, options.Username, options.Password)
            : HttpApiTransport.UsingNoAuth(addressUri);

        return new ArangoDBClient(transport);
    }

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
                foreach (var client in _arangoDbClients.Values)
                {
                    client.Dispose();
                }

                _arangoDbClients.Clear();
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
