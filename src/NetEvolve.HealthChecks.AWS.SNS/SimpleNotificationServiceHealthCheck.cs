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

    private readonly ConcurrentDictionary<(string Name, string TopicName), string> _topicArns = new();

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SimpleNotificationServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = GetClient(name, options);

        var (isTimelyResponse, error) = await ProbeAsync(client, name, options, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (error is not null)
        {
            return HealthCheckUnhealthy(failureStatus, name, error);
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private async Task<string?> ProbeAsync(
        AmazonSimpleNotificationServiceClient client,
        string name,
        SimpleNotificationServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Only a successful probe keeps the ARN, so every failure leads to a new lookup.
        var key = (name, options.TopicName!);
        if (!_topicArns.TryRemove(key, out var topicArn))
        {
            topicArn = await FindTopicArnAsync(client, options, cancellationToken).ConfigureAwait(false);
        }

        if (topicArn is null)
        {
            return $"Topic `{options.TopicName}` not found.";
        }

        try
        {
            if (!await FindSubscriptionAsync(client, topicArn, options, cancellationToken).ConfigureAwait(false))
            {
                return $"Subscription `{options.Subscription}` not found.";
            }
        }
        catch (NotFoundException)
        {
            return $"Topic `{options.TopicName}` not found.";
        }

        _topicArns[key] = topicArn;

        return null;
    }

    internal static async Task<string?> FindTopicArnAsync(
        IAmazonSimpleNotificationService client,
        SimpleNotificationServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var suffix = $":{options.TopicName}";
        var request = new ListTopicsRequest();

        do
        {
            var response = await client.ListTopicsAsync(request, cancellationToken).ConfigureAwait(false);
            ThrowIfNotOk(response.HttpStatusCode);

            var topic = response.Topics?.Find(x => x.TopicArn.EndsWith(suffix, StringComparison.Ordinal));
            if (topic is not null)
            {
                return topic.TopicArn;
            }

            request.NextToken = response.NextToken;
        } while (!string.IsNullOrEmpty(request.NextToken));

        return null;
    }

    internal static async Task<bool> FindSubscriptionAsync(
        IAmazonSimpleNotificationService client,
        string topicArn,
        SimpleNotificationServiceOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var request = new ListSubscriptionsByTopicRequest { TopicArn = topicArn };

        do
        {
            var response = await client.ListSubscriptionsByTopicAsync(request, cancellationToken).ConfigureAwait(false);
            ThrowIfNotOk(response.HttpStatusCode);

            if (
                response.Subscriptions?.Exists(x =>
                    x.SubscriptionArn.EndsWith(options.Subscription!, StringComparison.Ordinal)
                ) == true
            )
            {
                return true;
            }

            request.NextToken = response.NextToken;
        } while (!string.IsNullOrEmpty(request.NextToken));

        return false;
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
