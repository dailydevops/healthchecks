namespace NetEvolve.HealthChecks.Typesense;

using System.Threading;
using System.Threading.Tasks;
using global::Typesense;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(TypesenseOptions), acceptDefaultConfiguration: true)]
internal sealed partial class TypesenseHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        TypesenseOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ITypesenseClient>()
            : _serviceProvider.GetRequiredKeyedService<ITypesenseClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .RetrieveHealth(cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!response.Ok)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The node reports that it is not healthy.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
