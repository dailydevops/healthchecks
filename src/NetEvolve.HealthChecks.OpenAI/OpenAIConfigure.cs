namespace NetEvolve.HealthChecks.OpenAI;

using global::OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class OpenAIConfigure : IConfigureNamedOptions<OpenAIOptions>, IValidateOptions<OpenAIOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public OpenAIConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, OpenAIOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:OpenAI:{name}", options);
    }

    public void Configure(OpenAIOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, OpenAIOptions options)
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

        return options.ClientMode switch
        {
            ClientMode.ServiceProvider => ValidateServiceProviderMode(options),
            ClientMode.ApiKey => ValidateApiKeyMode(options),
            _ => Fail("The ClientMode value is invalid."),
        };
    }

    private ValidateOptionsResult ValidateServiceProviderMode(OpenAIOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<OpenAIClient>()
            : _serviceProvider.GetKeyedService<OpenAIClient>(options.KeyedService);

        if (client is null)
        {
            return Fail(
                $"No service of type `{nameof(OpenAIClient)}` registered. Please execute `services.AddSingleton<OpenAIClient>()` or set `{nameof(OpenAIOptions.ClientMode)}` to `{nameof(ClientMode)}.{nameof(ClientMode.ApiKey)}`."
            );
        }

        return Success;
    }

    private static ValidateOptionsResult ValidateApiKeyMode(OpenAIOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return Fail("The property ApiKey cannot be null or whitespace.");
        }

        if (options.Endpoint is { IsAbsoluteUri: false })
        {
            return Fail("The property Endpoint must be an absolute URI.");
        }

        return Success;
    }
}
