namespace NetEvolve.HealthChecks.OpenAI;

using System;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using global::OpenAI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(OpenAIOptions), acceptDefaultConfiguration: true)]
internal sealed partial class OpenAIHealthCheck
{
    private readonly ConcurrentDictionary<string, OpenAIClient> _clients = new(StringComparer.OrdinalIgnoreCase);

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        OpenAIOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        // The list of models is free of charge. The check must never send a request that consumes tokens.
        var (isTimelyResponse, _) = await client
            .GetOpenAIModelClient()
            .GetModelsAsync(cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }

    private OpenAIClient GetClient(string name, OpenAIOptions options)
    {
        if (options.ClientMode == ClientMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<OpenAIClient>()
                : _serviceProvider.GetRequiredKeyedService<OpenAIClient>(options.KeyedService);
        }

        // GetOrAdd alone can run the factory concurrently and would create surplus clients.
        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    private static OpenAIClient CreateClient(OpenAIOptions options)
    {
        // One request per check. The default policy of the client would repeat a failed request several times.
        var clientOptions = new OpenAIClientOptions { RetryPolicy = new ClientRetryPolicy(maxRetries: 0) };
        if (options.Endpoint is not null)
        {
            clientOptions.Endpoint = options.Endpoint;
        }

        return new OpenAIClient(new ApiKeyCredential(options.ApiKey!), clientOptions);
    }
}
