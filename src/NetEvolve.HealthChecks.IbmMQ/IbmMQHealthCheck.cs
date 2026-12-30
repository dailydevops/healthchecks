namespace NetEvolve.HealthChecks.IbmMQ;

using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using IBM.WMQ;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

/// <summary>
/// Health check implementation for IBM MQ, using the <c>IBMMQDotnetClient</c> package.
/// </summary>
[ConfigurableHealthCheck(typeof(IbmMQOptions), acceptDefaultConfiguration: true)]
internal sealed partial class IbmMQHealthCheck
{
    private const int MinimumInquiryTimeout = 30_000;

    // Inquiries on the same instance are not thread-safe, and a blocked one cannot be canceled. So probes share it.
    private static readonly ConditionalWeakTable<MQQueueManager, Task<bool>> _inquiries = [];

    /// <inheritdoc />
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        IbmMQOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var queueManager = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<MQQueueManager>()
            : _serviceProvider.GetRequiredKeyedService<MQQueueManager>(options.KeyedService);

        var (isTimelyResponse, isConnected) = await InquireAsync(
                queueManager,
                TimeSpan.FromMilliseconds(Math.Max(options.Timeout, MinimumInquiryTimeout)),
                cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!isConnected)
        {
            return HealthCheckUnhealthy(failureStatus, name, "IBM MQ Queue Manager is not connected.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<bool> InquireAsync(
        MQQueueManager queueManager,
        TimeSpan limit,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        Task<bool>? inquiry;
        lock (_inquiries)
        {
            if (!_inquiries.TryGetValue(queueManager, out inquiry) || inquiry.IsCompleted)
            {
                inquiry = Task.Run(() => Inquire(queueManager), CancellationToken.None);
                // Nobody else observes the failure if every probe stopped waiting.
                _ = inquiry.ContinueWith(
                    static task => _ = task.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default
                );
                _inquiries.AddOrUpdate(queueManager, inquiry);
            }
        }

        // The client needs several minutes to notice that the network or the queue manager disappeared.
        return await inquiry.WaitAsync(limit, cancellationToken).ConfigureAwait(false);
    }

    private static bool Inquire(MQQueueManager queueManager)
    {
        if (!queueManager.IsConnected)
        {
            return false;
        }

        // `IsConnected` is only the local state, reading an attribute sends a request to the queue manager.
        _ = queueManager.Platform;

        return true;
    }
}
