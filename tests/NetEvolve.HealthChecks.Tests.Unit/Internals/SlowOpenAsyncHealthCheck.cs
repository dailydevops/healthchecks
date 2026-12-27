namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using SourceGenerator.Attributes;

[GenerateSqlHealthCheck(typeof(SlowOpenConnection), typeof(SlowOpenOptions), true)]
internal sealed partial class SlowOpenAsyncHealthCheck;
