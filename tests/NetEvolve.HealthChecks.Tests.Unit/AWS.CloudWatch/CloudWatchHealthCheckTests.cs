namespace NetEvolve.HealthChecks.Tests.Unit.AWS.CloudWatch;

using System;
using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.CloudWatch;
using Amazon.CloudWatch.Model;
using Amazon.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.CloudWatch;

[TestGroup($"{nameof(AWS)}.{nameof(CloudWatch)}")]
public sealed class CloudWatchHealthCheckTests
{
    private const string TestName = $"{nameof(AWS)}.{nameof(CloudWatch)}";

    [Test]
    [Arguments("metric", "Healthy", 1)]
    [Arguments("composite", "Healthy", 2)]
    [Arguments("other", "Alarm `test` not found.", 2)]
    [Arguments("none", "Alarm `test` not found.", 2)]
    [Arguments("error", "Unexpected HTTP status code: InternalServerError.", 1)]
    public async Task CheckHealthAsync_WhenAlarmHasType_RequestsCompositeAlarmsOnlyIfNeeded(
        string existingAlarm,
        string expected,
        int expectedRequests,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new AlarmClient(existingAlarm);
        await using var provider = CreateProvider(client);

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Entries[TestName].Description).IsEqualTo($"{TestName}: {expected}");
            _ = await Assert.That(client.Requests).IsEqualTo(expectedRequests);
        }
    }

    private static ServiceProvider CreateProvider(AmazonCloudWatchClient client)
    {
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddAWSCloudWatch(TestName, options =>
            {
                options.ServiceUrl = "http://localhost:4566";
                options.AlarmName = "test";
                options.Timeout = 10_000;
            });
        var provider = services.BuildServiceProvider();
        var clients =
            (ConcurrentDictionary<string, AmazonCloudWatchClient>)
                typeof(CloudWatchHealthCheck)
                    .GetField("_clients", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(provider.GetRequiredService<CloudWatchHealthCheck>())!;
        clients[TestName] = client;

        return provider;
    }

    /// <summary>
    /// Returns composite alarms only if the request asks for them, as documented for the service.
    /// </summary>
    private sealed class AlarmClient(string existingAlarm)
        : AmazonCloudWatchClient(new AnonymousAWSCredentials(), RegionEndpoint.EUCentral1)
    {
        public int Requests { get; private set; }

        public override Task<DescribeAlarmsResponse> DescribeAlarmsAsync(
            DescribeAlarmsRequest request,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests++;

            var response = new DescribeAlarmsResponse
            {
                HttpStatusCode = existingAlarm == "error" ? HttpStatusCode.InternalServerError : HttpStatusCode.OK,
            };
            if (request.AlarmTypes?.Contains(AlarmType.CompositeAlarm.Value) == true)
            {
                response.CompositeAlarms = existingAlarm switch
                {
                    "composite" => [new CompositeAlarm { AlarmName = "test" }],
                    "other" => [new CompositeAlarm { AlarmName = "other" }],
                    _ => null,
                };
            }
            else
            {
                response.MetricAlarms = existingAlarm switch
                {
                    "metric" => [new MetricAlarm { AlarmName = "test" }],
                    "other" => [new MetricAlarm { AlarmName = "other" }],
                    _ => null,
                };
            }

            return Task.FromResult(response);
        }
    }
}
