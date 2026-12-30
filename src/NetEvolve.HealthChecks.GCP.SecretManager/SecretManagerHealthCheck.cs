namespace NetEvolve.HealthChecks.GCP.SecretManager;

using System.Threading;
using System.Threading.Tasks;
using Google.Cloud.SecretManager.V1;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SecretManagerOptions))]
internal sealed partial class SecretManagerHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        SecretManagerOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<SecretManagerServiceClient>()
            : _serviceProvider.GetRequiredKeyedService<SecretManagerServiceClient>(options.KeyedService);

        var (isTimelyResponse, _) = await client
            .GetSecretAsync(new SecretName(options.ProjectId, options.SecretId), cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }
}
