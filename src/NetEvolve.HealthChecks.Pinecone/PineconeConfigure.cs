namespace NetEvolve.HealthChecks.Pinecone;

using global::Pinecone;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class PineconeConfigure : IConfigureNamedOptions<PineconeOptions>, IValidateOptions<PineconeOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public PineconeConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, PineconeOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:Pinecone:{name}", options);
    }

    public void Configure(PineconeOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, PineconeOptions options)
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

        if (string.IsNullOrWhiteSpace(options.IndexName))
        {
            return Fail("The index name cannot be null or whitespace.");
        }

        return options.ClientMode switch
        {
            ClientMode.ServiceProvider => ValidateServiceProviderMode(options),
            ClientMode.ApiKey => ValidateApiKeyMode(options),
            _ => Fail("The ClientMode value is invalid."),
        };
    }

    private ValidateOptionsResult ValidateServiceProviderMode(PineconeOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<PineconeClient>()
            : _serviceProvider.GetKeyedService<PineconeClient>(options.KeyedService);

        if (client is null)
        {
            return Fail(
                $"No service of type `{nameof(PineconeClient)}` registered. Please register it, for example with `services.AddSingleton(new PineconeClient(apiKey))`, or set `{nameof(PineconeOptions.ClientMode)}` to `{nameof(ClientMode)}.{nameof(ClientMode.ApiKey)}`."
            );
        }

        return Success;
    }

    private static ValidateOptionsResult ValidateApiKeyMode(PineconeOptions options)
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
