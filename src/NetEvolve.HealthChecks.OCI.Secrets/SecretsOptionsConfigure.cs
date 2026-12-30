namespace NetEvolve.HealthChecks.OCI.Secrets;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class SecretsOptionsConfigure : IConfigureNamedOptions<SecretsOptions>, IValidateOptions<SecretsOptions>
{
    private readonly IConfiguration _configuration;

    public SecretsOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, SecretsOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:OCI:Secrets:{name}", options);
    }

    public void Configure(SecretsOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, SecretsOptions options)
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

        if (string.IsNullOrWhiteSpace(options.SecretId))
        {
            return Fail("The secret ID cannot be null or whitespace.");
        }

        return Success;
    }
}
