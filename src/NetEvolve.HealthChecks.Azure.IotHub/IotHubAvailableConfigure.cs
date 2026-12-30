namespace NetEvolve.HealthChecks.Azure.IotHub;

using System;
using System.Threading;
using global::Microsoft.Azure.Devices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class IotHubAvailableConfigure
    : IConfigureNamedOptions<IotHubAvailableOptions>,
        IValidateOptions<IotHubAvailableOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public IotHubAvailableConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, IotHubAvailableOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:AzureIotHub:{name}", options);
    }

    public void Configure(IotHubAvailableOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, IotHubAvailableOptions options)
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

        return options.Mode switch
        {
            ClientCreationMode.ServiceProvider => ValidateModeServiceProvider(options),
            ClientCreationMode.DefaultAzureCredentials => ValidateModeDefaultAzureCredentials(options),
            ClientCreationMode.ConnectionString => ValidateModeConnectionString(options),
            _ => Fail($"The mode `{options.Mode}` is not supported."),
        };
    }

    private static ValidateOptionsResult ValidateModeDefaultAzureCredentials(IotHubAvailableOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.HostName))
        {
            return Fail(
                $"The host name cannot be null or whitespace when using `{nameof(ClientCreationMode.DefaultAzureCredentials)}` mode."
            );
        }

        return Success;
    }

    private static ValidateOptionsResult ValidateModeConnectionString(IotHubAvailableOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return Fail(
                $"The connection string cannot be null or whitespace when using `{nameof(ClientCreationMode.ConnectionString)}` mode."
            );
        }

        return Success;
    }

    private ValidateOptionsResult ValidateModeServiceProvider(IotHubAvailableOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<ServiceClient>()
            : _serviceProvider.GetKeyedService<ServiceClient>(options.KeyedService);

        if (client is null)
        {
            return Fail($"No service of type `{nameof(ServiceClient)}` registered.");
        }

        return Success;
    }
}
