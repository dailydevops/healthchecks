namespace NetEvolve.HealthChecks.Apache.Solr;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Options for <see cref="SolrHealthCheck"/>.
/// </summary>
public sealed record SolrOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>ISolrBasicReadOnlyOperations&lt;string&gt;</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// Only used in the mode <c>ServiceProvider</c>.
    /// When specified, the health check will resolve the <c>ISolrBasicReadOnlyOperations&lt;string&gt;</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>ISolrBasicReadOnlyOperations&lt;string&gt;</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets how the Solr client is created (resolved from DI or created on demand).
    /// </summary>
    public ClientCreationMode CreationMode { get; set; }

    /// <summary>
    /// Gets or sets the URL of the Solr core or collection, e.g. <c>http://localhost:8983/solr/&lt;core&gt;</c>.
    /// </summary>
    /// <remarks>
    /// The URL must include the core or collection, because the ping endpoint exists per core.
    /// </remarks>
    [SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "As designed.")]
    public string BaseUrl { get; set; } = default!;

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    public int Timeout { get; set; } = 100;
}
