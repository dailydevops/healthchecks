namespace NetEvolve.HealthChecks.Dns;

using System;
using System.Net;
using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class DnsConfigure : IConfigureNamedOptions<DnsOptions>, IValidateOptions<DnsOptions>
{
    private readonly IConfiguration _configuration;

    public DnsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, DnsOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:Dns:{name}", options);
    }

    public void Configure(DnsOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, DnsOptions options)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Fail("The name cannot be null or whitespace.");
        }

        if (options is null)
        {
            return Fail("The option cannot be null.");
        }

        if (string.IsNullOrWhiteSpace(options.HostName))
        {
            return Fail("The host name cannot be null or whitespace.");
        }

        if (Uri.CheckHostName(options.HostName) == UriHostNameType.Unknown)
        {
            return Fail("The host name is not a valid host name.");
        }

        if (options.Timeout < Timeout.Infinite)
        {
            return Fail("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
        }

        foreach (var address in options.ExpectedAddresses)
        {
            if (!IPAddress.TryParse(address, out _))
            {
                return Fail($"The expected address `{address}` is not a valid IP address.");
            }
        }

        return Success;
    }
}
