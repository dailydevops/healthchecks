namespace SourceGenerator.Attributes;

using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Marks a health check class as configurable, indicating that it uses a specific options type for configuration.
/// This attribute is used by source generators to create configuration and validation infrastructure for health checks
/// that inherit from ConfigurableHealthCheckBase&lt;TConfiguration&gt;.
/// </summary>
/// <param name="optionsType">
/// The <see cref="Type"/> of the configuration options class used by the health check.
/// This type must be a reference type that implements <see cref="IEquatable{T}"/> and has a parameterless constructor.
/// The options type defines the configurable properties for the health check, such as connection strings, timeouts, or other service-specific settings.
/// </param>
/// <param name="includeWin32Handling">
/// Indicates whether to include Win32 error code handling in the generated health check code.
/// </param>
/// <param name="acceptDefaultConfiguration">
/// Indicates whether an options instance equal to a default-constructed <paramref name="optionsType"/> is considered valid configuration.
/// Set this to <see langword="true"/> for health checks whose defaults are fully functional, e.g. because the client is resolved from DI
/// instead of being built from the options. When <see langword="false"/> (default), the generated health check reports
/// "Missing configuration." whenever the resolved options equal the type's default value.
/// </param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
[ExcludeFromCodeCoverage]
[Conditional("SOURCEGENERATOR_ATTRIBUTES")]
#pragma warning disable CS9113, CA1019 // Parameter is unread.
public sealed class ConfigurableHealthCheckAttribute(
    Type optionsType,
    bool includeWin32Handling = false,
    bool acceptDefaultConfiguration = false
) : Attribute;
#pragma warning restore CS9113, CA1019 // Parameter is unread.
