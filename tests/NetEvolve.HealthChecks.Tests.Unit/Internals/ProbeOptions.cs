namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Threading;
using System.Threading.Tasks;

internal sealed record ProbeOptions
{
    public int Timeout { get; set; } = 100;

    public Func<CancellationToken, Task<bool>> Probe { get; set; } = static _ => Task.FromResult(true);
}
