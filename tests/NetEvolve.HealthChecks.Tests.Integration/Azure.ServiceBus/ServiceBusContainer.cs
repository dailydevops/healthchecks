namespace NetEvolve.HealthChecks.Tests.Integration.Azure.ServiceBus;

using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.ServiceBus;
using TestContainer = Testcontainers.ServiceBus.ServiceBusContainer;

public sealed class ServiceBusContainer : IAsyncInitializer, IAsyncDisposable
{
    public const string QueueName = "queue.1";
    public const string SubscriptionName = "subscription.1";
    public const string TopicName = "topic.1";

    private readonly TestContainer _container = new ServiceBusBuilder(
        /*dockerimage*/"mcr.microsoft.com/azure-messaging/servicebus-emulator:2.0.1"
    )
        .WithLogger(NullLogger.Instance)
        .WithAcceptLicenseAgreement(true)
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    /// <summary>
    /// Gets the connection string for the administration client.
    /// </summary>
    public string HttpConnectionString => _container.GetHttpConnectionString();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);

    /// <summary>
    /// Removes the raw response of the management API, which contains random identifiers and the current time.
    /// </summary>
    public static Argon.JToken? RemoveResponseDetails(Argon.JToken? token)
    {
        var exception = token?["results"]?[0]?["exception"];
        exception?["innerExceptions"]?.Parent?.Remove();

        var message = exception?["message"]?.ToString();
        var index = message?.IndexOf(" TrackingId:", StringComparison.Ordinal) ?? -1;
        if (index >= 0)
        {
            exception!["message"] = message![..index];
        }

        return token;
    }
}
