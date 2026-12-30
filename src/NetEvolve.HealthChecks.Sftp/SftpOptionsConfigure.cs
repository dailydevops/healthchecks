namespace NetEvolve.HealthChecks.Sftp;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class SftpOptionsConfigure : IConfigureNamedOptions<SftpOptions>, IValidateOptions<SftpOptions>
{
    private readonly IConfiguration _configuration;

    public SftpOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, SftpOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:Sftp:{name}", options);
    }

    public void Configure(SftpOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, SftpOptions options)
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

        if (string.IsNullOrWhiteSpace(options.Host))
        {
            return Fail("The host cannot be null or whitespace.");
        }

        if (options.Port is < 1 or > 65535)
        {
            return Fail("The port must be between 1 and 65535.");
        }

        if (string.IsNullOrWhiteSpace(options.HostKeyFingerprint) && !options.AllowUntrustedHostKey)
        {
            return Fail(
                "The host key fingerprint cannot be null or whitespace, unless untrusted host keys are allowed."
            );
        }

        if (string.IsNullOrWhiteSpace(options.Username))
        {
            return Fail("The user name cannot be null or whitespace.");
        }

        if (string.IsNullOrEmpty(options.Password) && string.IsNullOrWhiteSpace(options.PrivateKeyPath))
        {
            return Fail("Either the password or the path of the private key must be set.");
        }

        return Success;
    }
}
