namespace NetEvolve.HealthChecks.Tests.Unit.AWS.SNS;

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.SNS;

[TestGroup($"{nameof(AWS)}.{nameof(SNS)}")]
public sealed class SimpleNotificationServiceTopicLookupTests
{
    private const string TestName = "Orders";

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenCalledTwice_ShouldListTopicsOnlyOnce(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var server = await FakeSnsServer.StartAsync(TimeSpan.Zero, cancellationToken);
        await using var provider = CreateProvider(server.Address, timeout: 10_000);
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        var first = await service.CheckHealthAsync(cancellationToken);
        var second = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(first.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(second.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(server.ListTopicsRequests).IsEqualTo(1);
        }
    }

    [Test]
    [Timeout(15_000)]
    [Arguments(500)]
    [Arguments(2_000)]
    public async Task CheckHealthAsync_WhenAllPagesTogetherExceedTimeout_ShouldBeDegraded(
        int timeout,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // Three requests of one second each. With the longer timeout, every single one is fast enough.
        await using var server = await FakeSnsServer.StartAsync(TimeSpan.FromSeconds(1), cancellationToken);
        await using var provider = CreateProvider(server.Address, timeout);
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        var report = await service.CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Degraded);
    }

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenTopicIsDeletedAndRecreated_ShouldLookItUpAgain(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var server = await FakeSnsServer.StartAsync(TimeSpan.Zero, cancellationToken);
        await using var provider = CreateProvider(server.Address, timeout: 10_000);
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        _ = await service.CheckHealthAsync(cancellationToken);
        server.TopicExists = false;
        var deleted = await service.CheckHealthAsync(cancellationToken);
        var stillDeleted = await service.CheckHealthAsync(cancellationToken);
        server.TopicExists = true;
        var recreated = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(deleted.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That(deleted.Entries[TestName].Description)
                .IsEqualTo($"{TestName}: Topic `orders` not found.");
            _ = await Assert.That(stillDeleted.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(recreated.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(server.ListTopicsRequests).IsEqualTo(3);
        }
    }

    private static ServiceProvider CreateProvider(string address, int timeout)
    {
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddHealthChecks()
            .AddSimpleNotificationService(TestName, options =>
            {
                options.Mode = CreationMode.BasicAuthentication;
                options.AccessKey = "test";
                options.SecretKey = "test";
                options.ServiceUrl = address;
                options.TopicName = "orders";
                options.Subscription = "second";
                options.Timeout = timeout;
            });

        return services.BuildServiceProvider();
    }

    // One page of topics and two pages of subscriptions, the expected subscription is on the second one.
    private sealed class FakeSnsServer : IAsyncDisposable
    {
        private const string TopicArn = "arn:aws:sns:us-east-1:000000000000:orders";

        private readonly WebApplication _app;
        private readonly TimeSpan _delay;
        private int _listTopicsRequests;

        private FakeSnsServer(WebApplication app, TimeSpan delay)
        {
            _app = app;
            _delay = delay;
        }

        public string Address => _app.Urls.First();

        public bool TopicExists { get; set; } = true;

        public int ListTopicsRequests => Volatile.Read(ref _listTopicsRequests);

        public static async Task<FakeSnsServer> StartAsync(TimeSpan delay, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
            _ = builder.WebHost.UseKestrelCore();
#pragma warning disable CA2000 // The returned server owns the application
            var app = builder.Build();
#pragma warning restore CA2000
            app.Urls.Add("http://127.0.0.1:0");

            var server = new FakeSnsServer(app, delay);
            app.Run(server.RespondAsync);
            await app.StartAsync(cancellationToken);

            return server;
        }

        public ValueTask DisposeAsync() => _app.DisposeAsync();

        private async Task RespondAsync(HttpContext context)
        {
            using var reader = new StreamReader(context.Request.Body);
            var body = await reader.ReadToEndAsync(context.RequestAborted);
            await Task.Delay(_delay, context.RequestAborted);

            context.Response.ContentType = "text/xml";
            if (!TopicExists && !body.Contains("Action=ListTopics", StringComparison.Ordinal))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsync(
                    "<ErrorResponse xmlns=\"http://sns.amazonaws.com/doc/2010-03-31/\"><Error><Type>Sender</Type><Code>NotFound</Code><Message>Topic does not exist</Message></Error></ErrorResponse>",
                    context.RequestAborted
                );
                return;
            }

            await context.Response.WriteAsync(CreateResponse(body), context.RequestAborted);
        }

        private string CreateResponse(string body)
        {
            if (body.Contains("Action=ListTopics", StringComparison.Ordinal))
            {
                _ = Interlocked.Increment(ref _listTopicsRequests);
                return Envelope(
                    "ListTopics",
                    TopicExists
                        ? $"<Topics><member><TopicArn>{TopicArn}</TopicArn></member></Topics>"
                        : "<Topics></Topics>"
                );
            }

            return body.Contains("NextToken=", StringComparison.Ordinal)
                ? Envelope("ListSubscriptionsByTopic", Subscriptions("second"))
                : Envelope("ListSubscriptionsByTopic", $"{Subscriptions("first")}<NextToken>next</NextToken>");
        }

        private static string Subscriptions(string id) =>
            $"<Subscriptions><member><TopicArn>{TopicArn}</TopicArn><SubscriptionArn>{TopicArn}:{id}</SubscriptionArn></member></Subscriptions>";

        private static string Envelope(string action, string result) =>
            $"<{action}Response xmlns=\"http://sns.amazonaws.com/doc/2010-03-31/\"><{action}Result>{result}</{action}Result>"
            + $"<ResponseMetadata><RequestId>00000000-0000-0000-0000-000000000000</RequestId></ResponseMetadata></{action}Response>";
    }
}
