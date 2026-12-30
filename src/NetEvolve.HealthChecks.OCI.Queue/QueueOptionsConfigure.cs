namespace NetEvolve.HealthChecks.OCI.Queue;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class QueueOptionsConfigure : IConfigureNamedOptions<QueueOptions>, IValidateOptions<QueueOptions>
{
    private readonly IConfiguration _configuration;

    public QueueOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, QueueOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:OCI:Queue:{name}", options);
    }

    public void Configure(QueueOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, QueueOptions options)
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

        if (string.IsNullOrWhiteSpace(options.QueueId))
        {
            return Fail("The queue ID cannot be null or whitespace.");
        }

        return Success;
    }
}
