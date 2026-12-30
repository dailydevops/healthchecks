namespace NetEvolve.HealthChecks.Apache.Pulsar;

/// <summary>
/// Configuration options for the <see cref="PulsarHealthCheck"/>.
/// </summary>
public sealed record PulsarOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>IPulsarClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>IPulsarClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>IPulsarClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the topic that is used to check the connection to the broker.
    /// </summary>
    /// <remarks>
    /// The client needs the permission to consume from this topic. No message is read or written.
    /// Default value is <c>persistent://public/default/healthcheck</c>.
    /// </remarks>
    public string Topic { get; set; } = "persistent://public/default/healthcheck";

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// A broker that has not answered 10 seconds after the timeout is reported as unhealthy.
    /// With -1, the health check waits until the broker answers or the probe is canceled.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
