namespace NetEvolve.HealthChecks.Stripe;

using global::Stripe;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class StripeConfigure : IConfigureNamedOptions<StripeOptions>, IValidateOptions<StripeOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public StripeConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, StripeOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:Stripe:{name}", options);
    }

    public void Configure(StripeOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, StripeOptions options)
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

    private ValidateOptionsResult ValidateServiceProviderMode(StripeOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<IStripeClient>()
            : _serviceProvider.GetKeyedService<IStripeClient>(options.KeyedService);

        if (client is null)
        {
            return Fail(
                $"No service of type `{nameof(IStripeClient)}` registered. Please register it, for example with `services.AddSingleton<IStripeClient>(new StripeClient(apiKey))`, or set `{nameof(StripeOptions.ClientMode)}` to `{nameof(ClientMode)}.{nameof(ClientMode.ApiKey)}`."
            );
        }

        return Success;
    }

    private static ValidateOptionsResult ValidateApiKeyMode(StripeOptions options)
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
