namespace NetEvolve.HealthChecks.Tests.Unit.AWS.SNS;

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.Runtime;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.SNS;

[TestGroup($"{nameof(AWS)}.{nameof(SNS)}")]
public sealed class SimpleNotificationServiceHealthCheckTests
{
    [Test]
    public async Task FindSubscriptionAsync_WhenFirstPageMatches_ShouldStopThere(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new PagedClient(TimeSpan.Zero);
        var options = new SimpleNotificationServiceOptions { Subscription = "first", Timeout = Timeout.Infinite };

        // Act
        var (isTimely, found) = await SimpleNotificationServiceHealthCheck.FindSubscriptionAsync(
            client,
            "topic",
            options,
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(found).IsTrue();
            _ = await Assert.That(isTimely).IsTrue();
            _ = await Assert.That(client.Requests).IsEqualTo(1);
        }
    }

    [Test]
    public async Task FindSubscriptionAsync_WhenEarlierPageIsSlow_ShouldNotBeTimely(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new PagedClient(TimeSpan.FromSeconds(1));
        var options = new SimpleNotificationServiceOptions { Subscription = "second", Timeout = 500 };

        // Act
        var (isTimely, found) = await SimpleNotificationServiceHealthCheck.FindSubscriptionAsync(
            client,
            "topic",
            options,
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(found).IsTrue();
            _ = await Assert.That(isTimely).IsFalse();
            _ = await Assert.That(client.Requests).IsEqualTo(2);
        }
    }

    [Test]
    public async Task FindTopicArnAsync_WhenFirstPageIsEmpty_ShouldReturnTopicOfNextPage(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new StaticClient(HttpStatusCode.OK);
        var options = new SimpleNotificationServiceOptions { TopicName = "topic", Timeout = Timeout.Infinite };

        // Act
        var (_, topicArn) = await SimpleNotificationServiceHealthCheck.FindTopicArnAsync(
            client,
            options,
            cancellationToken
        );

        // Assert
        _ = await Assert.That(topicArn).IsEqualTo("arn:topic");
    }

    [Test]
    public async Task FindTopicArnAsync_WhenStatusCodeIsNotOk_ShouldThrow(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new StaticClient(HttpStatusCode.ServiceUnavailable);
        var options = new SimpleNotificationServiceOptions { TopicName = "topic", Timeout = Timeout.Infinite };

        // Act
        async Task Act() =>
            _ = await SimpleNotificationServiceHealthCheck.FindTopicArnAsync(client, options, cancellationToken);

        // Assert
        _ = await Assert.ThrowsAsync<InvalidOperationException>(Act);
    }

    [Test]
    public async Task FindSubscriptionAsync_WhenTopicHasNoSubscriptions_ShouldReturnFalse(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new StaticClient(HttpStatusCode.OK);
        var options = new SimpleNotificationServiceOptions { Subscription = "first", Timeout = Timeout.Infinite };

        // Act
        var (_, found) = await SimpleNotificationServiceHealthCheck.FindSubscriptionAsync(
            client,
            "topic",
            options,
            cancellationToken
        );

        // Assert
        _ = await Assert.That(found).IsFalse();
    }

    // Returns two pages, only the first one is delayed.
    private sealed class PagedClient(TimeSpan firstPageDelay)
        : AmazonSimpleNotificationServiceClient(new AnonymousAWSCredentials(), RegionEndpoint.EUWest1)
    {
        public int Requests { get; private set; }

        public override async Task<ListSubscriptionsByTopicResponse> ListSubscriptionsByTopicAsync(
            ListSubscriptionsByTopicRequest request,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            var isFirstPage = ++Requests == 1;
            if (isFirstPage)
            {
                await Task.Delay(firstPageDelay, cancellationToken);
            }

            return new ListSubscriptionsByTopicResponse
            {
                HttpStatusCode = HttpStatusCode.OK,
                NextToken = isFirstPage ? "next" : null,
                Subscriptions = [new Subscription { SubscriptionArn = isFirstPage ? "arn:first" : "arn:second" }],
            };
        }
    }

    // The first page of topics and the subscriptions are empty, the SDK returns null for empty lists.
    private sealed class StaticClient(HttpStatusCode statusCode)
        : AmazonSimpleNotificationServiceClient(new AnonymousAWSCredentials(), RegionEndpoint.EUWest1)
    {
        public override Task<ListTopicsResponse> ListTopicsAsync(
            ListTopicsRequest request,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                request.NextToken is null
                    ? new ListTopicsResponse { HttpStatusCode = statusCode, NextToken = "next" }
                    : new ListTopicsResponse
                    {
                        HttpStatusCode = statusCode,
                        Topics = [new Topic { TopicArn = "arn:topic" }],
                    }
            );
        }

        public override Task<ListSubscriptionsByTopicResponse> ListSubscriptionsByTopicAsync(
            ListSubscriptionsByTopicRequest request,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(new ListSubscriptionsByTopicResponse { HttpStatusCode = statusCode });
        }
    }
}
