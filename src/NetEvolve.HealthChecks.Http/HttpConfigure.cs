namespace NetEvolve.HealthChecks.Http;

using System;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

internal sealed class HttpConfigure : IConfigureNamedOptions<HttpOptions>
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
}
