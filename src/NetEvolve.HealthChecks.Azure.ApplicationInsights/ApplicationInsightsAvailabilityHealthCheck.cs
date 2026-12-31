namespace NetEvolve.HealthChecks.Azure.ApplicationInsights;

using System;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using OpenTelemetry;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(ApplicationInsightsAvailabilityOptions))]
internal sealed partial class ApplicationInsightsAvailabilityHealthCheck
{
    internal const string HttpClientName = "NetEvolve.HealthChecks.Azure.ApplicationInsights";

    private const int MaxRequests = 10;

    // The domains, within which the Azure Monitor exporter follows a redirect to another host.
    private static readonly string[] _trustedDomains =
    [
        ".monitor.azure.com",
        ".services.visualstudio.com",
        ".applicationinsights.azure.com",
        ".monitor.azure.us",
        ".applicationinsights.azure.us",
        ".monitor.azure.cn",
        ".applicationinsights.azure.cn",
    ];

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        ApplicationInsightsAvailabilityOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var connectionString = new DbConnectionStringBuilder { ConnectionString = GetConnectionString(options) };
        if (!connectionString.TryGetValue("InstrumentationKey", out var instrumentationKey))
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                "The connection string does not contain an instrumentation key."
            );
        }

        var httpClient = _serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName);

        var (isTimelyResponse, rejection) = await TrackEventAsync(
                httpClient,
                GetTrackUri(connectionString),
                CreateEvent(name, instrumentationKey),
                cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return rejection is null
            ? HealthCheckState(isTimelyResponse, name)
            : HealthCheckUnhealthy(failureStatus, name, rejection);
    }

    private string? GetConnectionString(ApplicationInsightsAvailabilityOptions options)
    {
        if (options.Mode == ApplicationInsightsClientCreationMode.ServiceProvider)
        {
            // Without a connection string, the exporter of the application uses the environment variable.
            var client = string.IsNullOrWhiteSpace(options.KeyedService)
                ? _serviceProvider.GetRequiredService<TelemetryClient>()
                : _serviceProvider.GetRequiredKeyedService<TelemetryClient>(options.KeyedService);

            return client.TelemetryConfiguration.ConnectionString
                ?? Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING");
        }

        using var configuration = new TelemetryConfiguration
        {
            ConnectionString =
                options.Mode == ApplicationInsightsClientCreationMode.InstrumentationKey
                    ? $"InstrumentationKey={options.InstrumentationKey}"
                    : options.ConnectionString,
        };
        options.ConfigureConfiguration?.Invoke(configuration);

        return configuration.ConnectionString;
    }

    // https://learn.microsoft.com/azure/azure-monitor/app/connection-strings
    internal static Uri GetTrackUri(DbConnectionStringBuilder connectionString)
    {
        var endpoint = "https://dc.services.visualstudio.com";

        if (connectionString.TryGetValue("IngestionEndpoint", out var explicitEndpoint))
        {
            endpoint = $"{explicitEndpoint}";
        }
        else if (connectionString.TryGetValue("EndpointSuffix", out var suffix))
        {
            var location = connectionString.TryGetValue("Location", out var region) ? $"{region}." : string.Empty;
            endpoint = $"https://{location}dc.{suffix}";
        }

        return new Uri($"{endpoint.TrimEnd('/')}/v2.1/track");
    }

    private static string CreateEvent(string name, object instrumentationKey)
    {
        var now = DateTimeOffset.UtcNow;

        return JsonSerializer.Serialize(
            new
            {
                name = "Event",
                time = now,
                iKey = instrumentationKey,
                data = new
                {
                    baseType = "EventData",
                    baseData = new
                    {
                        ver = 2,
                        name = "HealthCheck",
                        properties = new
                        {
                            source = "NetEvolve.HealthChecks",
                            HealthCheckName = name,
                            Timestamp = now.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture),
                        },
                    },
                },
            }
        );
    }

    /// <summary>Sends the event and returns the reason of a rejection, or <see langword="null"/>.</summary>
    private static async Task<string?> TrackEventAsync(
        HttpClient httpClient,
        Uri uri,
        string telemetry,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Like the exporter, the probe must not appear as a dependency in the telemetry of the application.
        using var suppression = SuppressInstrumentationScope.Begin();

        for (var requests = 1; ; requests++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = new StringContent(telemetry, new MediaTypeHeaderValue("application/json")),
            };
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

            switch (response.StatusCode)
            {
                // Resources that require Microsoft Entra authentication reject the unauthenticated request.
                case HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden:
                    return null;
                case HttpStatusCode.OK:
                    var result = await response
                        .Content.ReadFromJsonAsync<JsonElement>(cancellationToken)
                        .ConfigureAwait(false);
                    return result.GetProperty("itemsAccepted").GetInt32() > 0
                        ? null
                        : "The ingestion endpoint did not accept the telemetry.";
                case HttpStatusCode.TemporaryRedirect
                or HttpStatusCode.PermanentRedirect
                    when requests < MaxRequests && IsTrustedRedirect(uri, response.Headers.Location):
                    uri = response.Headers.Location!;
                    break;
                default:
                    return $"The ingestion endpoint rejected the telemetry with status code {(int)response.StatusCode}.";
            }
        }
    }

    // Same rules as the Azure Monitor exporter, otherwise the check is Healthy although the exporter drops the telemetry.
    internal static bool IsTrustedRedirect(Uri current, Uri? target)
    {
        if (target is not { IsAbsoluteUri: true } || target.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (string.Equals(current.IdnHost, target.IdnHost, StringComparison.OrdinalIgnoreCase))
        {
            return current.Scheme == Uri.UriSchemeHttps && current.Port == target.Port;
        }

        return current.IsDefaultPort
            && target.IsDefaultPort
            && _trustedDomains.Any(domain =>
                current.IdnHost.EndsWith(domain, StringComparison.OrdinalIgnoreCase)
                && target.IdnHost.EndsWith(domain, StringComparison.OrdinalIgnoreCase)
            );
    }
}
