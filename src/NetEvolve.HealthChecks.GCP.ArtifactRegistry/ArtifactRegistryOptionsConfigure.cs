namespace NetEvolve.HealthChecks.GCP.ArtifactRegistry;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class ArtifactRegistryOptionsConfigure
    : IConfigureNamedOptions<ArtifactRegistryOptions>,
        IValidateOptions<ArtifactRegistryOptions>
{
    private readonly IConfiguration _configuration;

    public ArtifactRegistryOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, ArtifactRegistryOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:GCP:ArtifactRegistry:{name}", options);
    }

    public void Configure(ArtifactRegistryOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, ArtifactRegistryOptions options)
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

        if (string.IsNullOrWhiteSpace(options.Location))
        {
            return Fail("The location cannot be null or whitespace.");
        }

        if (string.IsNullOrWhiteSpace(options.RepositoryId))
        {
            return Fail("The repository ID cannot be null or whitespace.");
        }

        return Success;
    }
}
