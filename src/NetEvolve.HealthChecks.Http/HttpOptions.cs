namespace NetEvolve.HealthChecks.Http;

using System;
using System.Collections.Generic;

/// <summary>
/// Options for <see cref="HttpHealthCheck"/>
/// </summary>
public sealed record HttpOptions
{
    /// <summary>
    /// The HTTP endpoint URI to check.
    /// </summary>
    /// <remarks>
    /// Can be relative or omitted if the <c>HttpClient</c> has a base address.
    /// </remarks>
#pragma warning disable CA1056 // URI-like properties should not be strings
    public string Uri { get; set; } = default!;
#pragma warning restore CA1056 // URI-like properties should not be strings

    /// <summary>
    /// HTTP method to use for the health check. Default is GET.
    /// </summary>
    public string HttpMethod { get; set; } = "GET";

    /// <summary>
    /// Expected HTTP status codes that indicate a healthy response. Default is 200.
    /// </summary>
    /// <remarks>
    /// Status codes from the configuration replace the default. In code, use <c>Clear</c> to remove the default before adding others.
    /// </remarks>
    public IList<int> ExpectedHttpStatusCodes { get; } = [200];

    /// <summary>
    /// HTTP headers to include in the request.
    /// </summary>
    public IDictionary<string, string> Headers { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// Gets or sets the key used to resolve the <c>HttpClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>HttpClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>HttpClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// The time in milliseconds after which a successful response is reported as degraded. Default is 5000ms (5 seconds).
    /// </summary>
    /// <remarks>
    /// This is not the upper limit of the request. The health check stops waiting after 30 seconds, or after this timeout
    /// if it is longer. The value -1 disables both.
    /// </remarks>
    public int Timeout { get; set; } = 5000;

    /// <summary>
    /// Optional content to include in the request body.
    /// </summary>
    public string? Content { get; set; }

    /// <summary>
    /// Content type for the request body. Default is "application/json".
    /// </summary>
    public string ContentType { get; set; } = "application/json";

    /// <summary>
    /// Indicates whether to follow redirect responses. Default is <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// When <see langword="false"/>, the status code of the first response is evaluated. The health check then uses its own <c>HttpClient</c>, so the settings of the application's <c>HttpClient</c>, such as the base address or default headers, do not apply.
    /// The value is ignored when <see cref="KeyedService"/> is set. In that case, the keyed <c>HttpClient</c> decides whether redirects are followed.
    /// </remarks>
    public bool AllowAutoRedirect { get; set; } = true;
}
