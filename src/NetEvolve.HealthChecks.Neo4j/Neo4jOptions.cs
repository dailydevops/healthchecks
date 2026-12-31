namespace NetEvolve.HealthChecks.Neo4j;

using global::Neo4j.Driver;

/// <summary>
/// Options for <see cref="Neo4jHealthCheck"/>
/// </summary>
#pragma warning disable S101 // Types should be named in PascalCase
public sealed record Neo4jOptions
#pragma warning restore S101 // Types should be named in PascalCase
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>IDriver</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>IDriver</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>IDriver</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// The timeout to use when connecting and executing tasks against database.
    /// </summary>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets or sets the access mode of the session used by the health check. Default is <see cref="AccessMode.Write"/>.
    /// </summary>
    /// <remarks>
    /// With the routing scheme <c>neo4j://</c>, <see cref="AccessMode.Write"/> needs a cluster with a leader.
    /// <see cref="AccessMode.Read"/> is also satisfied by a server which only serves reads.
    /// </remarks>
    public AccessMode DefaultAccessMode { get; set; } = AccessMode.Write;

    /// <summary>
    /// Gets or sets the name of the database to check.
    /// </summary>
    /// <remarks>
    /// When null or whitespace, the home database of the driver's user is checked.
    /// </remarks>
    public string? Database { get; set; }

    /// <summary>
    /// The command to execute against the database.
    /// </summary>
    /// <remarks>For internal use only.</remarks>
    public Func<IDriver, CancellationToken, Task<bool>> CommandAsync
    {
        get => field ?? DefaultCommandAsync;
        internal set;
    }

    internal Task<bool> DefaultCommandAsync(IDriver driver, CancellationToken cancellationToken) =>
        Neo4jHealthCheck.DefaultCommandAsync(driver, DefaultAccessMode, Database, cancellationToken);
}
