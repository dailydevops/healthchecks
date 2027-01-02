namespace NetEvolve.HealthChecks.Azure.MonitorLogs;

/// <summary>
/// Describes the mode used to create the <c>LogsQueryClient</c>.
/// </summary>
public enum ClientCreationMode
{
    /// <summary>
    /// Retrieves the <c>LogsQueryClient</c> from the <c>IServiceProvider</c>.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// Creates a new <c>LogsQueryClient</c> with the registered <c>TokenCredential</c>, or the <c>DefaultAzureCredential</c>.
    /// </summary>
    DefaultAzureCredentials = 1,
}
