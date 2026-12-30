namespace NetEvolve.HealthChecks.Azure.Kusto;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::Kusto.Data;
using global::Kusto.Data.Common;
using global::Kusto.Data.Net.Client;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KustoAvailableOptions))]
internal sealed partial class KustoAvailableHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, ICslQueryProvider> _queryProviders = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KustoAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var queryProvider = GetQueryProvider(name, options);
        var databaseName = string.IsNullOrWhiteSpace(options.DatabaseName)
            ? queryProvider.DefaultDatabaseName
            : options.DatabaseName;

        // An ordinary query only requires access to the database, `.show databases` requires cluster permissions.
        var (isTimelyResponse, result) = await queryProvider
            .ExecuteQueryAsync(databaseName, "print 1", null, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        using var reader = result;

        if (reader is null)
        {
            return HealthCheckUnhealthy(failureStatus, name, "Kusto query returned no result.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private ICslQueryProvider GetQueryProvider(string name, KustoAvailableOptions options)
    {
        // GetOrAdd alone can run the factory concurrently and would leak the surplus query provider.
        lock (_queryProviders)
        {
            return _queryProviders.GetOrAdd(
                name,
                static (_, options) =>
                    KustoClientFactory.CreateCslQueryProvider(
                        new KustoConnectionStringBuilder(GetConnectionString(options))
                    ),
                options
            );
        }
    }

    void IDisposable.Dispose()
    {
        foreach (var queryProvider in _queryProviders.Values)
        {
            queryProvider.Dispose();
        }

        _queryProviders.Clear();
    }

    private static string GetConnectionString(KustoAvailableOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return options.ConnectionString;
        }

        if (options.ClusterUri is not null)
        {
            return options.ClusterUri.ToString();
        }

        throw new InvalidOperationException("Either ConnectionString or ClusterUri must be provided.");
    }
}
