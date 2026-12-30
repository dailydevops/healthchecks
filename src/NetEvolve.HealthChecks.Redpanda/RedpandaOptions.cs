namespace NetEvolve.HealthChecks.Redpanda;

using Confluent.Kafka;

/// <summary>
/// Options for <see cref="RedpandaHealthCheck"/>.
/// </summary>
public sealed record RedpandaOptions
{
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
