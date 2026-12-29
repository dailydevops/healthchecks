namespace NetEvolve.HealthChecks.AWS.SNS;

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SimpleNotificationServiceOptions))]
internal sealed partial class SimpleNotificationServiceHealthCheck
{
    private static async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SimpleNotificationServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = CreateClient(options);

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

    private static AmazonSimpleNotificationServiceClient CreateClient(SimpleNotificationServiceOptions options)
    {
        var config = new AmazonSimpleNotificationServiceConfig { ServiceURL = options.ServiceUrl };

        var credentials = options.GetCredentials();

        return (credentials is not null, options.RegionEndpoint is not null) switch
        {
            (true, true) => new AmazonSimpleNotificationServiceClient(credentials, options.RegionEndpoint),
            (true, false) => new AmazonSimpleNotificationServiceClient(credentials, config),
            (false, true) => new AmazonSimpleNotificationServiceClient(options.RegionEndpoint),
            _ => new AmazonSimpleNotificationServiceClient(config),
        };
    }
}
