namespace NetEvolve.HealthChecks.Weaviate;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class WeaviateOptionsConfigure
    : IConfigureNamedOptions<WeaviateOptions>,
        IValidateOptions<WeaviateOptions>
{
    private readonly IConfiguration _configuration;

    public WeaviateOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, WeaviateOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:Weaviate:{name}", options);
    }

    public void Configure(WeaviateOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, WeaviateOptions options)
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

        return Success;
    }
}
