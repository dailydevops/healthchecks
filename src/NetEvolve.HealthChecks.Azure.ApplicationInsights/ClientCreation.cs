namespace NetEvolve.HealthChecks.Azure.ApplicationInsights;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.DependencyInjection;

internal sealed class ClientCreation : IDisposable
{
    private readonly ConcurrentDictionary<string, TelemetryClient> _telemetryClients = new(StringComparer.Ordinal);
    private bool _disposedValue;

    internal TelemetryClient GetTelemetryClient<TOptions>(
        string name,
        TOptions options,
        IServiceProvider serviceProvider
    )
        where TOptions : class, IApplicationInsightsOptions
    {
        if (options.Mode == ApplicationInsightsClientCreationMode.ServiceProvider)
        {
            // If the mode is ServiceProvider, we should not cache the TelemetryClient.
            // Instead, we will retrieve it directly from the service provider each time.
            return serviceProvider.GetRequiredService<TelemetryClient>();
        }

        lock (_telemetryClients)
        {
            return _telemetryClients.GetOrAdd(name, static (_, options) => CreateTelemetryClient(options), options);
        }
    }

    internal static TelemetryClient CreateTelemetryClient<TOptions>(TOptions options)
        where TOptions : class, IApplicationInsightsOptions
    {
#pragma warning disable IDE0010 // Add missing cases
        switch (options.Mode)
        {
            case ApplicationInsightsClientCreationMode.ConnectionString:
#pragma warning disable CA2000 // Dispose objects before losing scope
                var config = new TelemetryConfiguration { EnableLiveMetrics = false };
#pragma warning restore CA2000 // Dispose objects before losing scope
                if (!string.IsNullOrEmpty(options.ConnectionString))
                {
                    config.ConnectionString = options.ConnectionString;
                }

                options.ConfigureConfiguration?.Invoke(config);
                return new TelemetryClient(config);
            case ApplicationInsightsClientCreationMode.InstrumentationKey:
#pragma warning disable CA2000 // Dispose objects before losing scope
                var configWithKey = new TelemetryConfiguration { EnableLiveMetrics = false };
#pragma warning restore CA2000 // Dispose objects before losing scope
                if (!string.IsNullOrEmpty(options.InstrumentationKey))
                {
                    // TelemetryConfiguration.InstrumentationKey was removed in v3, the connection string is the replacement.
                    configWithKey.ConnectionString = $"InstrumentationKey={options.InstrumentationKey}";
                }

                options.ConfigureConfiguration?.Invoke(configWithKey);
                return new TelemetryClient(configWithKey);
            default:
                throw new UnreachableException($"Invalid client creation mode `{options.Mode}`.");
        }
#pragma warning restore IDE0010 // Add missing cases
    }

    [SuppressMessage(
        "Blocker Code Smell",
        "S2953:Methods named \"Dispose\" should implement \"IDisposable.Dispose\"",
        Justification = "As designed."
    )]
    private void Dispose(bool disposing)
    {
        if (!_disposedValue)
        {
            if (disposing)
            {
                foreach (var client in _telemetryClients.Values)
                {
                    client.TelemetryConfiguration.Dispose();
                }

                _telemetryClients.Clear();
            }

            _disposedValue = true;
        }
    }

    void IDisposable.Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
