namespace NetEvolve.HealthChecks.AWS.CertificateManager;

using Amazon;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

internal sealed class CertificateManagerConfigure
    : IConfigureNamedOptions<CertificateManagerOptions>,
        IValidateOptions<CertificateManagerOptions>
{
    private readonly IConfiguration _configuration;

    public CertificateManagerConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, CertificateManagerOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:AWSCertificateManager:{name}", options);

        // The binder cannot convert a string to a RegionEndpoint and skips the value.
        var region = _configuration[$"HealthChecks:AWSCertificateManager:{name}:{nameof(options.RegionEndpoint)}"];
        if (!string.IsNullOrWhiteSpace(region))
        {
            options.RegionEndpoint = RegionEndpoint.GetBySystemName(region);
        }
    }

    public void Configure(CertificateManagerOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, CertificateManagerOptions options)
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

        if (string.IsNullOrWhiteSpace(options.CertificateArn))
        {
            return ValidateOptionsResult.Fail("The certificate ARN cannot be null or whitespace.");
        }

        if (options.ExpiryThreshold < TimeSpan.Zero)
        {
            return ValidateOptionsResult.Fail("The expiry threshold cannot be negative.");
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
