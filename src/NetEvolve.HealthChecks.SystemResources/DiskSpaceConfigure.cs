namespace NetEvolve.HealthChecks.SystemResources;

using System;
using System.IO;
using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class DiskSpaceConfigure : IConfigureNamedOptions<DiskSpaceOptions>, IValidateOptions<DiskSpaceOptions>
{
    private readonly IConfiguration _configuration;

    public DiskSpaceConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, DiskSpaceOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:DiskSpace:{name}", options);
    }

    public void Configure(DiskSpaceOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, DiskSpaceOptions options)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Fail("The name cannot be null or whitespace.");
        }

        if (options is null)
        {
            return Fail("The option cannot be null.");
        }

        if (string.IsNullOrWhiteSpace(options.Path))
        {
            return Fail("The path cannot be null or whitespace.");
        }

        if (!Path.IsPathFullyQualified(options.Path))
        {
            return Fail("The path must be fully qualified.");
        }

        if (options.DegradedBelowMegabytes < 0 || options.UnhealthyBelowMegabytes < 0)
        {
            return Fail("The thresholds cannot be negative.");
        }

        if (options.DegradedBelowMegabytes == 0 && options.UnhealthyBelowMegabytes == 0)
        {
            return Fail("At least one threshold must be greater than 0.");
        }

        if (
            options.UnhealthyBelowMegabytes > 0
            && options.DegradedBelowMegabytes > 0
            && options.DegradedBelowMegabytes <= options.UnhealthyBelowMegabytes
        )
        {
            return Fail("The threshold for degraded must be greater than the threshold for unhealthy.");
        }

        if (options.Timeout < Timeout.Infinite)
        {
            return Fail("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
        }

        return Success;
    }
}
