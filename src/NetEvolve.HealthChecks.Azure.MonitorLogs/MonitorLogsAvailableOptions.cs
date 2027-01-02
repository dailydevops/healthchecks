namespace NetEvolve.HealthChecks.Azure.MonitorLogs;

using System;
using global::Azure.Monitor.Query.Logs;

/// <summary>
/// Options for the <see cref="MonitorLogsAvailableHealthCheck"/>.
/// </summary>
public sealed record MonitorLogsAvailableOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>LogsQueryClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>LogsQueryClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>LogsQueryClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the mode to create the client.
    /// </summary>
    public ClientCreationMode? Mode { get; set; }

    /// <summary>
    /// Gets or sets the id of the Log Analytics workspace. This value is required.
    /// </summary>
    public string? WorkspaceId { get; set; }

    /// <summary>
    /// Gets or sets the service uri. If it is not set, the client uses the endpoint of the Azure public cloud.
    /// </summary>
    public Uri? ServiceUri { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets or sets the lambda to configure the <see cref="LogsQueryClientOptions"/>.
    /// </summary>
    public Action<LogsQueryClientOptions>? ConfigureClientOptions { get; set; }
}
