namespace NetEvolve.HealthChecks.Azure.DigitalTwin;

using System;
using global::Azure.DigitalTwins.Core;

/// <summary>
/// Options for the <see cref="DigitalTwinAvailableHealthCheck"/>.
/// </summary>
public sealed record DigitalTwinAvailableOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>DigitalTwinsClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// When specified, the health check will resolve the <c>DigitalTwinsClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>DigitalTwinsClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the mode to create the client.
    /// </summary>
    public ClientCreationMode? Mode { get; set; }

    /// <summary>
    /// Gets or sets the service uri.
    /// </summary>
    public Uri? ServiceUri { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets or sets the lambda to configure the <see cref="DigitalTwinsClientOptions"/>.
    /// </summary>
    public Action<DigitalTwinsClientOptions>? ConfigureClientOptions { get; set; }
}
