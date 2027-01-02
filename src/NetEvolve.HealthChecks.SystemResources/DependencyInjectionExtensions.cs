namespace NetEvolve.HealthChecks.SystemResources;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SourceGenerator.Attributes;

/// <summary>
/// Extensions methods for <see cref="IHealthChecksBuilder"/> with custom Health Checks.
/// </summary>
[HealthCheckHelper]
public static partial class DependencyInjectionExtensions
{
    private static readonly string[] _diskSpaceTags = ["system", "disk"];
    private static readonly string[] _processMemoryTags = ["system", "memory"];

    /// <summary>
    /// Adds a health check for the free space of a drive.
    /// </summary>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/>.</param>
    /// <param name="name">The name of the health check. The name is used to identify the configuration object.</param>
    /// <param name="options">An optional action to configure.</param>
    /// <param name="tags">A list of additional tags that can be used to filter sets of health checks. Optional.</param>
    /// <exception cref="ArgumentNullException">The <paramref name="builder"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentNullException">The <paramref name="name"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The <paramref name="name"/> is empty or <c>whitespace</c>.</exception>
    /// <exception cref="ArgumentException">The <paramref name="name"/> is already in use.</exception>
    /// <exception cref="ArgumentNullException">The <paramref name="tags"/> is <see langword="null" />.</exception>
    public static IHealthChecksBuilder AddDiskSpace(
        [NotNull] this IHealthChecksBuilder builder,
        [NotNull] string name,
        Action<DiskSpaceOptions>? options = null,
        params string[] tags
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(tags);

        if (!builder.IsServiceTypeRegistered<DiskSpaceMarker>())
        {
            _ = builder
                .Services.AddSingleton<DiskSpaceMarker>()
                .AddSingleton<DiskSpaceHealthCheck>()
                .ConfigureOptions<DiskSpaceConfigure>();
        }

        builder.ThrowIfNameIsAlreadyUsed<DiskSpaceHealthCheck>(name);

        if (options is not null)
        {
            _ = builder.Services.Configure(name, options);
        }

        return builder.AddCheck<DiskSpaceHealthCheck>(
            name,
            HealthStatus.Unhealthy,
            _diskSpaceTags.Union(tags, StringComparer.OrdinalIgnoreCase)
        );
    }

    /// <summary>
    /// Adds a health check for the memory that the process uses.
    /// </summary>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/>.</param>
    /// <param name="name">The name of the health check. The name is used to identify the configuration object.</param>
    /// <param name="options">An optional action to configure.</param>
    /// <param name="tags">A list of additional tags that can be used to filter sets of health checks. Optional.</param>
    /// <exception cref="ArgumentNullException">The <paramref name="builder"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentNullException">The <paramref name="name"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The <paramref name="name"/> is empty or <c>whitespace</c>.</exception>
    /// <exception cref="ArgumentException">The <paramref name="name"/> is already in use.</exception>
    /// <exception cref="ArgumentNullException">The <paramref name="tags"/> is <see langword="null" />.</exception>
    public static IHealthChecksBuilder AddProcessMemory(
        [NotNull] this IHealthChecksBuilder builder,
        [NotNull] string name,
        Action<ProcessMemoryOptions>? options = null,
        params string[] tags
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(tags);

        if (!builder.IsServiceTypeRegistered<ProcessMemoryMarker>())
        {
            _ = builder
                .Services.AddSingleton<ProcessMemoryMarker>()
                .AddSingleton<ProcessMemoryHealthCheck>()
                .ConfigureOptions<ProcessMemoryConfigure>();
        }

        builder.ThrowIfNameIsAlreadyUsed<ProcessMemoryHealthCheck>(name);

        if (options is not null)
        {
            _ = builder.Services.Configure(name, options);
        }

        return builder.AddCheck<ProcessMemoryHealthCheck>(
            name,
            HealthStatus.Unhealthy,
            _processMemoryTags.Union(tags, StringComparer.OrdinalIgnoreCase)
        );
    }

    private sealed partial class DiskSpaceMarker;

    private sealed partial class ProcessMemoryMarker;
}
