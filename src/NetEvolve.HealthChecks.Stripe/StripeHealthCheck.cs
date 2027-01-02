namespace NetEvolve.HealthChecks.Stripe;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::Stripe;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(StripeOptions), acceptDefaultConfiguration: true)]
internal sealed partial class StripeHealthCheck
{
    private readonly ConcurrentDictionary<string, IStripeClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        StripeOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        // Reading the balance changes nothing. A restricted key with read access to the balance is enough.
        var (isTimelyResponse, _) = await new BalanceService(client)
            .GetAsync(requestOptions: null, cancellationToken: cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }

    private IStripeClient GetClient(string name, StripeOptions options)
    {
        if (options.ClientMode == ClientMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<IStripeClient>()
                : _serviceProvider.GetRequiredKeyedService<IStripeClient>(options.KeyedService);
        }

        // GetOrAdd alone can run the factory concurrently and would create surplus clients.
        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    private static StripeClient CreateClient(StripeOptions options) =>
        new(
            apiKey: options.ApiKey,
            // One request per check. The default of the client library repeats a failed request.
            httpClient: new SystemNetHttpClient(maxNetworkRetries: 0),
            // The client appends the path to this value, so it must not end with a slash.
            apiBase: options.Endpoint?.ToString().TrimEnd('/')
        );
}
