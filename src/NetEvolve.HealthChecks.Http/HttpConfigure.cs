namespace NetEvolve.HealthChecks.Http;

using System;
using System.Linq;
using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using static Microsoft.Extensions.Options.ValidateOptionsResult;

internal sealed class HttpConfigure : IConfigureNamedOptions<HttpOptions>, IValidateOptions<HttpOptions>
{
    private readonly IConfiguration _configuration;

    public HttpConfigure(IConfiguration configuration) => _configuration = configuration;

    public void Configure(string? name, HttpOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var section = _configuration.GetSection($"HealthChecks:Http:{name}");

        // The binder adds to an existing list, so the default would stay an accepted status code.
        if (section.GetSection(nameof(HttpOptions.ExpectedHttpStatusCodes)).GetChildren().Any())
        {
            options.ExpectedHttpStatusCodes.Clear();
        }

        section.Bind(options);
    }

    public void Configure(HttpOptions options) => Configure(Options.DefaultName, options);

    public ValidateOptionsResult Validate(string? name, HttpOptions options)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Fail("The name cannot be null or whitespace.");
        }

        if (options is null)
        {
            return Fail("The option cannot be null.");
        }

        if (string.IsNullOrWhiteSpace(options.HttpMethod))
        {
            return Fail("The HTTP method cannot be null or whitespace.");
        }

        if (options.Timeout < Timeout.Infinite)
        {
            return Fail("The timeout value must be a positive number in milliseconds or -1 for an infinite timeout.");
        }

        return Success;
    }
}
