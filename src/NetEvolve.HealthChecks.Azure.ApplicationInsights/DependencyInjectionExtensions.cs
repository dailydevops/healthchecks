namespace NetEvolve.HealthChecks.Azure.ApplicationInsights;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SourceGenerator.Attributes;

/// <summary>
/// Extensions methods for <see cref="IHealthChecksBuilder"/> with custom Health Checks.
/// </summary>
[HealthCheckHelper]
public static partial class DependencyInjectionExtensions
{
    private static readonly string[] _defaultTags = ["azure", "applicationinsights", "telemetry"];

    /// <summary>
    /// Adds a health check for Azure Application Insights, to check that the ingestion endpoint accepts telemetry.
    /// </summary>
    /// <remarks>
    /// Each check sends one custom event to the ingestion endpoint. The status codes 401 and 403 count as reachable, because
    /// resources that require Microsoft Entra authentication reject the unauthenticated request. For those resources, the
    /// check does not prove that telemetry is accepted.
    /// </remarks>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/>.</param>
    /// <param name="name">The name of the <see cref="ApplicationInsightsAvailabilityHealthCheck"/>.</param>
    /// <param name="options">An optional action to configure.</param>
    /// <param name="tags">A list of additional tags that can be used to filter sets of health checks. Optional.</param>
    /// <exception cref="ArgumentNullException">The <paramref name="builder"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentNullException">The <paramref name="name"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The <paramref name="name"/> is <see langword="null" /> or <c>whitespace</c>.</exception>
    /// <exception cref="ArgumentException">The <paramref name="name"/> is already in use.</exception>
    /// <exception cref="ArgumentNullException">The <paramref name="tags"/> is <see langword="null" />.</exception>
    public static IHealthChecksBuilder AddApplicationInsightsAvailability(
        [NotNull] this IHealthChecksBuilder builder,
        [NotNull] string name,
        Action<ApplicationInsightsAvailabilityOptions>? options = null,
        params string[] tags
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(tags);

        if (!builder.IsServiceTypeRegistered<ApplicationInsightsCheckMarker>())
        {
            _ = builder
                .Services.AddSingleton<ApplicationInsightsCheckMarker>()
                .AddSingleton<ApplicationInsightsAvailabilityHealthCheck>()
                .ConfigureOptions<ApplicationInsightsAvailabilityConfigure>();

            // The check follows only the redirects that the Azure Monitor exporter follows.
            _ = builder
                .Services.AddHttpClient(ApplicationInsightsAvailabilityHealthCheck.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
                .RemoveAllLoggers();
        }

        builder.ThrowIfNameIsAlreadyUsed<ApplicationInsightsAvailabilityHealthCheck>(name);

        if (options is not null)
        {
            _ = builder.Services.Configure(name, options);
        }

        return builder.AddCheck<ApplicationInsightsAvailabilityHealthCheck>(
            name,
            HealthStatus.Unhealthy,
            _defaultTags.Union(tags, StringComparer.OrdinalIgnoreCase)
        );
    }

    private sealed partial class ApplicationInsightsCheckMarker;
}
