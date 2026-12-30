namespace NetEvolve.HealthChecks.GCP.SecretManager;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class SecretManagerOptionsConfigure
    : IConfigureNamedOptions<SecretManagerOptions>,
        IValidateOptions<SecretManagerOptions>
{
    private readonly IConfiguration _configuration;

    public SecretManagerOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, SecretManagerOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:GCP:SecretManager:{name}", options);
    }

    public void Configure(SecretManagerOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, SecretManagerOptions options)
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

        if (string.IsNullOrWhiteSpace(options.ProjectId))
        {
            return Fail("The project ID cannot be null or whitespace.");
        }

        if (string.IsNullOrWhiteSpace(options.SecretId))
        {
            return Fail("The secret ID cannot be null or whitespace.");
        }

        return Success;
    }
}
