namespace NetEvolve.HealthChecks.AWS.CloudWatch;

using System;
using System.Collections.Concurrent;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Amazon.CloudWatch;
using Amazon.CloudWatch.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(CloudWatchOptions))]
internal sealed partial class CloudWatchHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonCloudWatchClient> _clients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        CloudWatchOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        var request = new DescribeAlarmsRequest { AlarmNames = [options.AlarmName] };

        var (isTimelyResponse, response) = await client
            .DescribeAlarmsAsync(request, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (response.HttpStatusCode != HttpStatusCode.OK)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"Unexpected HTTP status code: {response.HttpStatusCode}."
            );
        }

        var metricAlarmFound = response.MetricAlarms?.Exists(x =>
            string.Equals(x.AlarmName, options.AlarmName, StringComparison.Ordinal)
        )
            ?? false;
        var compositeAlarmFound = response.CompositeAlarms?.Exists(x =>
            string.Equals(x.AlarmName, options.AlarmName, StringComparison.Ordinal)
        )
            ?? false;
        var found = metricAlarmFound || compositeAlarmFound;

        if (!found)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Alarm `{options.AlarmName}` not found.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private AmazonCloudWatchClient GetClient(string name, CloudWatchOptions options)
    {
        // GetOrAdd alone can run the factory concurrently and would leak the surplus client.
        lock (_clients)
        {
            return _clients.GetOrAdd(name, static (_, options) => CreateClient(options), options);
        }
    }

    void IDisposable.Dispose()
    {
        foreach (var client in _clients.Values)
        {
            client.Dispose();
        }

        _clients.Clear();
    }

    private static AmazonCloudWatchClient CreateClient(CloudWatchOptions options)
    {
        var config = new AmazonCloudWatchConfig();
        // Both properties reset each other, even if the assigned value is null.
        if (!string.IsNullOrWhiteSpace(options.ServiceUrl))
        {
            config.ServiceURL = options.ServiceUrl;
            config.AuthenticationRegion = options.RegionEndpoint?.SystemName;
        }
        else
        {
            config.RegionEndpoint = options.RegionEndpoint;
        }

        var credentials = options.GetCredentials();

        return credentials is null
            ? new AmazonCloudWatchClient(config)
            : new AmazonCloudWatchClient(credentials, config);
    }
}
