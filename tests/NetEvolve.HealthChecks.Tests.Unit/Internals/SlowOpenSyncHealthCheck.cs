namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using SourceGenerator.Attributes;

[GenerateSqlHealthCheck(typeof(SlowOpenConnection), typeof(SlowOpenOptions), false)]
internal sealed partial class SlowOpenSyncHealthCheck;
