namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

internal static class HealthCheckRunner
{
    /// <summary>
    /// Registers a single health check, runs it and returns its result.
    /// </summary>
    public static async Task<HealthReportEntry> RunAsync(
        Action<IHealthChecksBuilder> register,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var services = new ServiceCollection();
        register(
            services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).AddHealthChecks()
        );
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        return report.Entries.Values.Single();
    }
}
