namespace NetEvolve.HealthChecks.KurrentDb;

using System.Threading.Tasks;
using KurrentDB.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KurrentDbOptions), acceptDefaultConfiguration: true)]
internal sealed partial class KurrentDbHealthCheck
{
    private const string StreamName = "netevolve-healthchecks";

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KurrentDbOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<KurrentDBClient>()
            : _serviceProvider.GetRequiredKeyedService<KurrentDBClient>(options.KeyedService);

        var commandTask = options.CommandAsync.Invoke(client, cancellationToken);

        var (isTimelyResponse, result) = await commandTask
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!result)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                "The KurrentDB health check command returned a failed result."
            );
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(KurrentDBClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Only administrators may read `$all` by default. The stream does not have to exist, any answer is sufficient.
        using var result = client.ReadStreamAsync(
            Direction.Backwards,
            StreamName,
            StreamPosition.End,
            maxCount: 1,
            cancellationToken: cancellationToken
        );
        _ = await result.ReadState.ConfigureAwait(false);

        return true;
    }
}
