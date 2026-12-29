namespace NetEvolve.HealthChecks.Tests.Unit.Azure.ServiceBus;

using System;
using System.Threading.Tasks;
using global::Azure.Messaging.ServiceBus;

internal sealed class TrackingServiceBusClient : ServiceBusClient
{
    public TrackingServiceBusReceiver Receiver { get; } = new TrackingServiceBusReceiver();

    public bool IsDisposed { get; private set; }

    public Exception? DisposeException { get; set; }

    public override ServiceBusReceiver CreateReceiver(string queueName) => Receiver;

    public override ServiceBusReceiver CreateReceiver(string topicName, string subscriptionName) => Receiver;

#pragma warning disable CA2215 // The parameterless base constructor is for mocking only, there is nothing to dispose
    public override async ValueTask DisposeAsync()
#pragma warning restore CA2215
    {
        // Completes asynchronously, so a caller which does not wait sees IsDisposed still unset.
        await Task.Delay(100).ConfigureAwait(false);
        IsDisposed = true;

        if (DisposeException is not null)
        {
            throw DisposeException;
        }
    }
}
