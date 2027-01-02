namespace NetEvolve.HealthChecks.Grpc;

using global::Grpc.Health.V1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class GrpcConfigure : IConfigureNamedOptions<GrpcOptions>, IValidateOptions<GrpcOptions>
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public GrpcConfigure(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public void Configure(string? name, GrpcOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:Grpc:{name}", options);
    }

    public void Configure(GrpcOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, GrpcOptions options)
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
            ClientMode.Address => ValidateAddressMode(options),
            _ => Fail("The ClientMode value is invalid."),
        };
    }

    private ValidateOptionsResult ValidateServiceProviderMode(GrpcOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetService<Health.HealthClient>()
            : _serviceProvider.GetKeyedService<Health.HealthClient>(options.KeyedService);

        if (client is null)
        {
            return Fail(
                $"No service of type `{nameof(Health.HealthClient)}` registered. Please register it, for example with `services.AddGrpcClient<Health.HealthClient>(...)`, or set `{nameof(GrpcOptions.ClientMode)}` to `{nameof(ClientMode)}.{nameof(ClientMode.Address)}`."
            );
        }

        return Success;
    }

    private static ValidateOptionsResult ValidateAddressMode(GrpcOptions options)
    {
        if (options.Address is null)
        {
            return Fail("The property Address cannot be null.");
        }

        if (!options.Address.IsAbsoluteUri)
        {
            return Fail("The property Address must be an absolute URI.");
        }

        if (options.Address.Scheme != Uri.UriSchemeHttp && options.Address.Scheme != Uri.UriSchemeHttps)
        {
            return Fail("The property Address must use the scheme http or https.");
        }

        return Success;
    }
}
