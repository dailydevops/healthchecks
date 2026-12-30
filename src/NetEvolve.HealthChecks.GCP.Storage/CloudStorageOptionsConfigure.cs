namespace NetEvolve.HealthChecks.GCP.Storage;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class CloudStorageOptionsConfigure
    : IConfigureNamedOptions<CloudStorageOptions>,
        IValidateOptions<CloudStorageOptions>
{
    private readonly IConfiguration _configuration;

    public CloudStorageOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, CloudStorageOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:GCP:Storage:{name}", options);
    }

    public void Configure(CloudStorageOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, CloudStorageOptions options)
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

        if (string.IsNullOrWhiteSpace(options.BucketName))
        {
            return Fail("The bucket name cannot be null or whitespace.");
        }

        return Success;
    }
}
