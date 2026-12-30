namespace NetEvolve.HealthChecks.Smtp;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class SmtpOptionsConfigure : IConfigureNamedOptions<SmtpOptions>, IValidateOptions<SmtpOptions>
{
    private readonly IConfiguration _configuration;

    public SmtpOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, SmtpOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:Smtp:{name}", options);
    }

    public void Configure(SmtpOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, SmtpOptions options)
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

        if (!string.IsNullOrWhiteSpace(options.Username) && string.IsNullOrEmpty(options.Password))
        {
            return Fail("The password cannot be null or empty if a user name is set.");
        }

        return Success;
    }
}
