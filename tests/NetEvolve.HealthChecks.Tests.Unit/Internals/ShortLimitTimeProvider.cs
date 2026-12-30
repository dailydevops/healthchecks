namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Threading;

/// <summary>
/// Records the limit of a probe and shortens it, so that the tests do not have to wait for it.
/// </summary>
internal sealed class ShortLimitTimeProvider : TimeProvider
{
    public TimeSpan? Limit { get; private set; }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        Limit = dueTime;

        return base.CreateTimer(callback, state, TimeSpan.FromMilliseconds(300), period);
    }
}
