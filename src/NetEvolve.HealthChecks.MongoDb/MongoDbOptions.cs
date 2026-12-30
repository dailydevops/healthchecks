namespace NetEvolve.HealthChecks.MongoDb;

using MongoDB.Driver;

/// <summary>
/// Options for <see cref="MongoDbHealthCheck"/>
/// </summary>
public sealed record MongoDbOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>MongoClient</c> or <c>IMongoClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>MongoClient</c> or <c>IMongoClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>MongoClient</c> or <c>IMongoClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// The timeout to use when connecting and executing tasks against database.
    /// </summary>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// The command to execute against the database.
    /// </summary>
    /// <remarks>For internal use only.</remarks>
    public Func<MongoClient, CancellationToken, Task<bool>> CommandAsync { get; internal set; } =
        MongoDbHealthCheck.DefaultCommandAsync;
}
