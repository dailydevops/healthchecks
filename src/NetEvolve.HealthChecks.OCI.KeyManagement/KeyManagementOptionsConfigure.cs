namespace NetEvolve.HealthChecks.OCI.KeyManagement;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class KeyManagementOptionsConfigure
    : IConfigureNamedOptions<KeyManagementOptions>,
        IValidateOptions<KeyManagementOptions>
{
    private readonly IConfiguration _configuration;

    public KeyManagementOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, KeyManagementOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:OCI:KeyManagement:{name}", options);
    }

    public void Configure(KeyManagementOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, KeyManagementOptions options)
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

        if (string.IsNullOrWhiteSpace(options.KeyId))
        {
            return Fail("The key ID cannot be null or whitespace.");
        }

        return Success;
    }
}
