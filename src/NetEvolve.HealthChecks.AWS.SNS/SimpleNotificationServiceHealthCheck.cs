namespace NetEvolve.HealthChecks.AWS.SNS;

using System;
using System.Collections.Concurrent;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SimpleNotificationServiceOptions))]
internal sealed partial class SimpleNotificationServiceHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, AmazonSimpleNotificationServiceClient> _clients = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SimpleNotificationServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        var (isTimelyTopic, topicArn) = await FindTopicArnAsync(client, options, cancellationToken)
            .ConfigureAwait(false);

        if (topicArn is null)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Topic `{options.TopicName}` not found.");
        }

        var (isTimelySubscription, found) = await FindSubscriptionAsync(client, topicArn, options, cancellationToken)
            .ConfigureAwait(false);

        if (!found)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Subscription `{options.Subscription}` not found.");
        }

        return HealthCheckState(isTimelyTopic && isTimelySubscription, name);
    }

    internal static async Task<(bool IsTimely, string? TopicArn)> FindTopicArnAsync(
        IAmazonSimpleNotificationService client,
        SimpleNotificationServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var suffix = $":{options.TopicName}";
        var request = new ListTopicsRequest();
        var isTimely = true;

        do
        {
            var (isTimelyPage, response) = await client
                .ListTopicsAsync(request, cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);
            ThrowIfNotOk(response.HttpStatusCode);
            isTimely &= isTimelyPage;

            var topic = response.Topics?.Find(x => x.TopicArn.EndsWith(suffix, StringComparison.Ordinal));
            if (topic is not null)
            {
                return (isTimely, topic.TopicArn);
            }

            request.NextToken = response.NextToken;
        } while (!string.IsNullOrEmpty(request.NextToken));

        return (isTimely, null);
    }

    internal static async Task<(bool IsTimely, bool Found)> FindSubscriptionAsync(
        IAmazonSimpleNotificationService client,
        string topicArn,
        SimpleNotificationServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var request = new ListSubscriptionsByTopicRequest { TopicArn = topicArn };
        var isTimely = true;

        do
        {
            var (isTimelyPage, response) = await client
                .ListSubscriptionsByTopicAsync(request, cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);
            ThrowIfNotOk(response.HttpStatusCode);
            isTimely &= isTimelyPage;

            if (
                response.Subscriptions?.Exists(x =>
                    x.SubscriptionArn.EndsWith(options.Subscription!, StringComparison.Ordinal)
                ) == true
            )
            {
                return (isTimely, true);
            }

            request.NextToken = response.NextToken;
        } while (!string.IsNullOrEmpty(request.NextToken));

        return (isTimely, false);
    }

    private static void ThrowIfNotOk(HttpStatusCode statusCode)
    {
        if (statusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException($"Invalid response from AWS: {statusCode}");
        }
    }

    private AmazonSimpleNotificationServiceClient GetClient(string name, SimpleNotificationServiceOptions options)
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

    private static AmazonSimpleNotificationServiceClient CreateClient(SimpleNotificationServiceOptions options)
    {
        var config = new AmazonSimpleNotificationServiceConfig();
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
            ? new AmazonSimpleNotificationServiceClient(config)
            : new AmazonSimpleNotificationServiceClient(credentials, config);
    }
}
