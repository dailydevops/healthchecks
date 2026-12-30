namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SourceGenerator.Attributes;

/// <summary>
/// Exposes the generated code around a probe.
/// </summary>
[ConfigurableHealthCheck(typeof(ProbeOptions), acceptDefaultConfiguration: true)]
internal sealed partial class ProbeHealthCheck
{
    private static async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // Unused, but part of the signature that the generated code calls
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        ProbeOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        return HealthCheckState(await options.Probe(cancellationToken).ConfigureAwait(false), name);
    }
}
