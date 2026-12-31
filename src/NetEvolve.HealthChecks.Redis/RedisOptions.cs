namespace NetEvolve.HealthChecks.Redis;

/// <summary>
/// Represents the options for a Redis database.
/// </summary>
public sealed record RedisOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>IConnectionMultiplexer</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// Only used in the mode <c>ServiceProvider</c>.
    /// When specified, the health check will resolve the <c>IConnectionMultiplexer</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>IConnectionMultiplexer</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the connection string for the Redis database.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Gets or sets the connection handle mode for the Redis database.
    /// </summary>
    public ConnectionHandleMode Mode { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for the Redis database operations. Default value is 100.
    /// </summary>
    public int Timeout { get; set; } = 100;
}
