namespace NetEvolve.HealthChecks.SendGrid;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class SendGridOptionsConfigure
    : IConfigureNamedOptions<SendGridOptions>,
        IValidateOptions<SendGridOptions>
{
    private readonly IConfiguration _configuration;

    public SendGridOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, SendGridOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:SendGrid:{name}", options);
    }

    public void Configure(SendGridOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, SendGridOptions options)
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
