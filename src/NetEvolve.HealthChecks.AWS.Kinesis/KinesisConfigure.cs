namespace NetEvolve.HealthChecks.AWS.Kinesis;

using Amazon;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

internal sealed class KinesisConfigure : IConfigureNamedOptions<KinesisOptions>, IValidateOptions<KinesisOptions>
{
    private readonly IConfiguration _configuration;

    public KinesisConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, KinesisOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:AWSKinesis:{name}", options);

        // The binder cannot convert a string to a RegionEndpoint and skips the value.
        var region = _configuration[$"HealthChecks:AWSKinesis:{name}:{nameof(options.RegionEndpoint)}"];
        if (!string.IsNullOrWhiteSpace(region))
        {
            options.RegionEndpoint = RegionEndpoint.GetBySystemName(region);
        }
    }

    public void Configure(KinesisOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, KinesisOptions options)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ValidateOptionsResult.Fail("The name cannot be null or whitespace.");
        }

        if (options is null)
        {
            return ValidateOptionsResult.Fail("The option cannot be null.");
        }

        if (options.Timeout < Timeout.Infinite)
        {
            return ValidateOptionsResult.Fail(
                "The timeout value must be a positive number in milliseconds or -1 for an infinite timeout."
            );
        }

        if (string.IsNullOrWhiteSpace(options.StreamName))
        {
            return ValidateOptionsResult.Fail("The stream name cannot be null or whitespace.");
        }

        if (string.IsNullOrWhiteSpace(options.ServiceUrl) && options.RegionEndpoint is null)
        {
            return ValidateOptionsResult.Fail("The service URL or the region endpoint must be set.");
        }

        if (options.Mode is CreationMode.BasicAuthentication)
        {
            if (string.IsNullOrWhiteSpace(options.AccessKey))
            {
                return ValidateOptionsResult.Fail("The access key cannot be null or whitespace.");
            }
            if (string.IsNullOrWhiteSpace(options.SecretKey))
            {
                return ValidateOptionsResult.Fail("The secret key cannot be null or whitespace.");
            }
        }
        else if (!string.IsNullOrWhiteSpace(options.AccessKey) || !string.IsNullOrWhiteSpace(options.SecretKey))
        {
            return ValidateOptionsResult.Fail(
                "The access key and the secret key require the mode. Set `Mode` to `BasicAuthentication` or remove the keys."
            );
        }

        return ValidateOptionsResult.Success;
    }
}
