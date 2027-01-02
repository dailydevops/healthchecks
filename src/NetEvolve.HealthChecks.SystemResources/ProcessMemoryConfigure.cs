namespace NetEvolve.HealthChecks.SystemResources;

using System;
using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class ProcessMemoryConfigure
    : IConfigureNamedOptions<ProcessMemoryOptions>,
        IValidateOptions<ProcessMemoryOptions>
{
    private readonly IConfiguration _configuration;

    public ProcessMemoryConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, ProcessMemoryOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:ProcessMemory:{name}", options);
    }

    public void Configure(ProcessMemoryOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, ProcessMemoryOptions options)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Fail("The name cannot be null or whitespace.");
        }

        if (options is null)
        {
            return Fail("The option cannot be null.");
        }

        if (options.DegradedAboveMegabytes < 0 || options.UnhealthyAboveMegabytes < 0)
        {
            return Fail("The thresholds cannot be negative.");
        }

        if (options.DegradedAboveMegabytes == 0 && options.UnhealthyAboveMegabytes == 0)
        {
            return Fail("At least one threshold must be greater than 0.");
        }

        if (options.UnhealthyAboveMegabytes > 0 && options.DegradedAboveMegabytes >= options.UnhealthyAboveMegabytes)
        {
            return Fail("The threshold for degraded must be less than the threshold for unhealthy.");
        }

        if (options.Timeout < Timeout.Infinite)
        {
            return Fail("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
        }

        return Success;
    }
}
