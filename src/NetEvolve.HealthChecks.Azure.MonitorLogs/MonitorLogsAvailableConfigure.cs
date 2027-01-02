namespace NetEvolve.HealthChecks.Azure.MonitorLogs;

using System;
using System.Threading;
using global::Azure.Monitor.Query.Logs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class MonitorLogsAvailableConfigure
    : IConfigureNamedOptions<MonitorLogsAvailableOptions>,
        IValidateOptions<MonitorLogsAvailableOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public MonitorLogsAvailableConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, MonitorLogsAvailableOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:AzureMonitorLogs:{name}", options);
    }

    public void Configure(MonitorLogsAvailableOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, MonitorLogsAvailableOptions options)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Fail("The name cannot be null or whitespace.");
        }

        if (options is null)
        {
            return Fail("The option cannot be null.");
        }

        if (options.Timeout < Timeout.Infinite)
        {
            return Fail("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
        }

        if (string.IsNullOrWhiteSpace(options.WorkspaceId))
        {
            return Fail("The workspace id cannot be null or whitespace.");
        }

        return options.Mode switch
        {
            ClientCreationMode.ServiceProvider => ValidateModeServiceProvider(options),
            ClientCreationMode.DefaultAzureCredentials => ValidateModeDefaultAzureCredentials(options),
            _ => Fail($"The mode `{options.Mode}` is not supported."),
        };
    }

    private static ValidateOptionsResult ValidateModeDefaultAzureCredentials(MonitorLogsAvailableOptions options)
    {
        if (options.ServiceUri is { IsAbsoluteUri: false })
        {
            return Fail(
                $"The service url must be an absolute url when using `{nameof(ClientCreationMode.DefaultAzureCredentials)}` mode."
            );
        }

        return Success;
    }

    private ValidateOptionsResult ValidateModeServiceProvider(MonitorLogsAvailableOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<LogsQueryClient>()
            : _serviceProvider.GetKeyedService<LogsQueryClient>(options.KeyedService);

        if (client is null)
        {
            return Fail($"No service of type `{nameof(LogsQueryClient)}` registered.");
        }

        return Success;
    }
}
