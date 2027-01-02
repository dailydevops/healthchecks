namespace NetEvolve.HealthChecks.OCI.ContainerRegistry;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class ContainerRegistryOptionsConfigure
    : IConfigureNamedOptions<ContainerRegistryOptions>,
        IValidateOptions<ContainerRegistryOptions>
{
    private readonly IConfiguration _configuration;

    public ContainerRegistryOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, ContainerRegistryOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:OCI:ContainerRegistry:{name}", options);
    }

    public void Configure(ContainerRegistryOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, ContainerRegistryOptions options)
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

        if (string.IsNullOrWhiteSpace(options.RepositoryId))
        {
            return Fail("The repository ID cannot be null or whitespace.");
        }

        return Success;
    }
}
