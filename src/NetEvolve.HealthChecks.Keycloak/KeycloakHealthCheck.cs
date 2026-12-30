namespace NetEvolve.HealthChecks.Keycloak;

using System.Threading.Tasks;
using global::Keycloak.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(KeycloakOptions), acceptDefaultConfiguration: true)]
internal sealed partial class KeycloakHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        KeycloakOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clientProvider = _serviceProvider.GetRequiredService<KeycloakClientProvider>();
        var client = clientProvider.GetClient(name, options, _serviceProvider);

        // The client logs in synchronously, so without the worker the login would block the caller and escape the timeout.
        var (isTimelyResponse, resultIsValid) = await Task.Run(
                () => options.CommandAsync.Invoke(client, cancellationToken),
                cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!resultIsValid)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The command did not return a valid result.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    internal static async Task<bool> DefaultCommandAsync(KeycloakClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Logs in like every other call. The server info is not used here, because it lists all providers of the server
        // and can no longer be read as soon as a new Keycloak version adds a property type unknown to the client.
        var configuration = await client.GetOpenIDConfigurationAsync("master", cancellationToken).ConfigureAwait(false);
        return configuration?.Issuer is not null;
    }
}
