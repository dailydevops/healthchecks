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
    public override ValueTask DisposeAsync()
#pragma warning restore CA2215
    {
        IsDisposed = true;
        return DisposeException is null ? ValueTask.CompletedTask : ValueTask.FromException(DisposeException);
    }
}
