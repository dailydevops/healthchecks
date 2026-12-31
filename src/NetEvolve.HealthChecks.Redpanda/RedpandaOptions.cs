namespace NetEvolve.HealthChecks.Redpanda;

using Confluent.Kafka;

/// <summary>
/// Options for <see cref="RedpandaHealthCheck"/>.
/// </summary>
public sealed record RedpandaOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>IProducer&lt;string, string&gt;</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// Only used in the mode <c>ServiceProvider</c>.
    /// When specified, the health check will resolve the <c>IProducer&lt;string, string&gt;</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>IProducer&lt;string, string&gt;</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// The name of the topic to produce messages to.
    /// </summary>
    public string Topic { get; set; } = default!;

    /// <summary>
    /// Gets or sets the mode to access / create the producer.
    /// </summary>
    /// <remarks>
    /// The default <see cref="ProducerHandleMode.ServiceProvider"/> needs a registered <c>IProducer&lt;string, string&gt;</c>.
    /// </remarks>
    public ProducerHandleMode Mode { get; set; }

    /// <summary>
    /// Gets or sets the configuration for the producer.
    /// </summary>
    /// <remarks>
    /// Only used, and then required, when <see cref="Mode"/> is <see cref="ProducerHandleMode.Create"/>.
    /// </remarks>
    public ProducerConfig Configuration { get; set; } = default!;

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    public int Timeout { get; set; } = 100;
}
