namespace NetEvolve.HealthChecks.OCI.Functions;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Oci.FunctionsService;
using Oci.FunctionsService.Models;
using Oci.FunctionsService.Requests;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(FunctionsOptions))]
internal sealed partial class FunctionsHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        FunctionsOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<FunctionsManagementClient>()
            : _serviceProvider.GetRequiredKeyedService<FunctionsManagementClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .GetFunction(
                new GetFunctionRequest { FunctionId = options.FunctionId },
                cancellationToken: cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        var state = response.Function.LifecycleState;
        if (state is not (Function.LifecycleStateEnum.Active or Function.LifecycleStateEnum.Updating))
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected function state: {state}.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
