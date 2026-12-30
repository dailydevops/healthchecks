namespace NetEvolve.HealthChecks.OCI.NoSQL;

using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class NoSQLOptionsConfigure : IConfigureNamedOptions<NoSQLOptions>, IValidateOptions<NoSQLOptions>
{
    private readonly IConfiguration _configuration;

    public NoSQLOptionsConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, NoSQLOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _configuration.Bind($"HealthChecks:OCI:NoSQL:{name}", options);
    }

    public void Configure(NoSQLOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, NoSQLOptions options)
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

        if (string.IsNullOrWhiteSpace(options.TableNameOrId))
        {
            return Fail("The table name or ID cannot be null or whitespace.");
        }

        return Success;
    }
}
