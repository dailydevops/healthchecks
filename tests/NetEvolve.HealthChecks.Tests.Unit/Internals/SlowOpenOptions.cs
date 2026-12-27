namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

internal sealed record SlowOpenOptions
{
    public string? ConnectionString { get; set; }

    public int Timeout { get; set; }

    public string Command { get; set; } = "SELECT 1;";
}
