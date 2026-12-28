namespace NetEvolve.HealthChecks.Tests.Unit.Azure.ServiceBus;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Messaging.ServiceBus;

internal sealed class TrackingServiceBusReceiver : ServiceBusReceiver
{
    public Exception? PeekException { get; set; }

    public bool IsDisposed { get; private set; }

    public override Task<ServiceBusReceivedMessage> PeekMessageAsync(
        long? fromSequenceNumber = null,
        CancellationToken cancellationToken = default
    ) =>
        PeekException is null
            ? Task.FromResult<ServiceBusReceivedMessage>(null!)
            : Task.FromException<ServiceBusReceivedMessage>(PeekException);

#pragma warning disable CA2215 // The parameterless base constructor is for mocking only, there is nothing to dispose
    public override ValueTask DisposeAsync()
#pragma warning restore CA2215
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}
