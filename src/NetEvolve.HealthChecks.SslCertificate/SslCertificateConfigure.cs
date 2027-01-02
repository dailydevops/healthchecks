namespace NetEvolve.HealthChecks.SslCertificate;

using System;
using System.Net;
using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class SslCertificateConfigure
    : IConfigureNamedOptions<SslCertificateOptions>,
        IValidateOptions<SslCertificateOptions>
{
    private readonly IConfiguration _configuration;

    public SslCertificateConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, SslCertificateOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        // A policy can weaken the validation, so the configuration can neither create nor change one.
        var chainPolicy = options.ChainPolicy;
        options.ChainPolicy = null;
        _configuration.Bind($"HealthChecks:SslCertificate:{name}", options);
        options.ChainPolicy = chainPolicy;
    }

    public void Configure(SslCertificateOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, SslCertificateOptions options)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Fail("The name cannot be null or whitespace.");
        }

        if (options is null)
        {
            return Fail("The option cannot be null.");
        }

        if (string.IsNullOrWhiteSpace(options.Host))
        {
            return Fail("The host cannot be null or whitespace.");
        }

        if (Uri.CheckHostName(options.Host) == UriHostNameType.Unknown)
        {
            return Fail("The host is not a valid host name.");
        }

        if (options.Port is < IPEndPoint.MinPort + 1 or > IPEndPoint.MaxPort)
        {
            return Fail("The port must be a number from 1 to 65535.");
        }

        if (options.ExpiryThreshold < TimeSpan.Zero)
        {
            return Fail("The expiry threshold cannot be negative.");
        }

        if (options.Timeout < Timeout.Infinite)
        {
            return Fail("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
        }

        return Success;
    }
}
