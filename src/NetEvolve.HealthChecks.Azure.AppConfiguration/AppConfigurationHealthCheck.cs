namespace NetEvolve.HealthChecks.Azure.AppConfiguration;

using System.Threading;
using System.Threading.Tasks;
using global::Azure.Data.AppConfiguration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(AppConfigurationOptions))]
internal sealed partial class AppConfigurationHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        AppConfigurationOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ConfigurationClient>()
            : _serviceProvider.GetRequiredKeyedService<ConfigurationClient>(options.KeyedService);

        var (isTimelyResponse, _) = await client
            .GetConfigurationSettingAsync(options.Key, options.Label, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }
}
