namespace NetEvolve.HealthChecks.Azure.MonitorLogs;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Identity;
using global::Azure.Monitor.Query.Logs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(MonitorLogsAvailableOptions))]
internal sealed partial class MonitorLogsAvailableHealthCheck
{
    // The query reads no table, so it does not depend on the content of the workspace.
    private const string Query = "print 1";

    private readonly ConcurrentDictionary<string, LogsQueryClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        MonitorLogsAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        var (isTimelyResponse, _) = await client
            .QueryWorkspaceAsync(
                options.WorkspaceId,
                Query,
                LogsQueryTimeRange.All,
                cancellationToken: cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }

    private LogsQueryClient GetClient(string name, MonitorLogsAvailableOptions options)
    {
        if (options.Mode == ClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<LogsQueryClient>()
                : _serviceProvider.GetRequiredKeyedService<LogsQueryClient>(options.KeyedService);
        }

        // GetOrAdd alone can run the factory concurrently and would create surplus clients.
        lock (_clients)
        {
            return _clients.GetOrAdd(
                name,
                static (_, state) => CreateClient(state.options, state._serviceProvider),
                (options, _serviceProvider)
            );
        }
    }

    private static LogsQueryClient CreateClient(MonitorLogsAvailableOptions options, IServiceProvider serviceProvider)
    {
        var clientOptions = new LogsQueryClientOptions();
        options.ConfigureClientOptions?.Invoke(clientOptions);

        var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();

        return options.ServiceUri is null
            ? new LogsQueryClient(tokenCredential, clientOptions)
            : new LogsQueryClient(options.ServiceUri, tokenCredential, clientOptions);
    }
}
