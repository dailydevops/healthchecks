namespace NetEvolve.HealthChecks.OCI.Streaming;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class StreamingOptionsConfigure
    : IConfigureNamedOptions<StreamingOptions>,
        IValidateOptions<StreamingOptions>
{
    private readonly IConfiguration _configuration;

    public StreamingOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, StreamingOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:OCI:Streaming:{name}", options);
    }

    public void Configure(StreamingOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, StreamingOptions options)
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

        if (string.IsNullOrWhiteSpace(options.StreamId))
        {
            return Fail("The stream ID cannot be null or whitespace.");
        }

        return Success;
    }
}
