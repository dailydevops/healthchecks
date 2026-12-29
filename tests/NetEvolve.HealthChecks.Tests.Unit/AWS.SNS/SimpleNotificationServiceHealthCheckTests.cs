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
}
