namespace NetEvolve.HealthChecks.Ollama;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class OllamaConfigure : IConfigureNamedOptions<OllamaOptions>, IValidateOptions<OllamaOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public OllamaConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, OllamaOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:Ollama:{name}", options);
    }

    public void Configure(OllamaOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, OllamaOptions options)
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
            ClientMode.ServiceUrl => ValidateServiceUrlMode(options),
            _ => Fail("The ClientMode value is invalid."),
        };
    }

    private ValidateOptionsResult ValidateServiceProviderMode(OllamaOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<OllamaApiClient>()
            : _serviceProvider.GetKeyedService<OllamaApiClient>(options.KeyedService);

        if (client is null)
        {
            return Fail(
                $"No service of type `{nameof(OllamaApiClient)}` registered. Please execute `services.AddSingleton<OllamaApiClient>()` or set `{nameof(OllamaOptions.ClientMode)}` to `{nameof(ClientMode)}.{nameof(ClientMode.ServiceUrl)}`."
            );
        }

        return Success;
    }

    private static ValidateOptionsResult ValidateServiceUrlMode(OllamaOptions options)
    {
        if (options.Uri is null)
        {
            return Fail("The property Uri cannot be null.");
        }

        if (!options.Uri.IsAbsoluteUri)
        {
            return Fail("The property Uri must be an absolute URI.");
        }

        return Success;
    }
}
