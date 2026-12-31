namespace NetEvolve.HealthChecks.Azure.ApplicationInsights;

using System;
using Microsoft.ApplicationInsights.Extensibility;

/// <summary>
/// Options for the <see cref="ApplicationInsightsAvailabilityHealthCheck"/>.
/// </summary>
public sealed record ApplicationInsightsAvailabilityOptions : IApplicationInsightsOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>TelemetryClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// Only used in the mode <c>ServiceProvider</c>.
    /// When specified, the health check will resolve the <c>TelemetryClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>TelemetryClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the connection string for Application Insights.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Gets or sets the instrumentation key for Application Insights.
    /// </summary>
    public string? InstrumentationKey { get; set; }

    /// <summary>
    /// Gets or sets the creation mode for the TelemetryClient.
    /// </summary>
    public ApplicationInsightsClientCreationMode? Mode { get; set; }

    /// <summary>
    /// The timeout to use when connecting and executing tasks against Application Insights.
    /// </summary>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets or sets the lambda to configure the <see cref="TelemetryConfiguration"/>.
    /// </summary>
    /// <remarks>
    /// The health check only uses the resulting <see cref="TelemetryConfiguration.ConnectionString"/>, because it sends
    /// its request without a <c>TelemetryClient</c>. Other settings have no effect.
    /// </remarks>
    public Action<TelemetryConfiguration>? ConfigureConfiguration { get; set; }
}
