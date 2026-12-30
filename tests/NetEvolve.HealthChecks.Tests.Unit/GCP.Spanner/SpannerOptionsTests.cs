namespace NetEvolve.HealthChecks.Tests.Unit.GCP.Spanner;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.Spanner;

[TestGroup($"{nameof(GCP)}.{nameof(Spanner)}")]
public sealed class SpannerOptionsTests
{
    [Test]
    public async Task Options_NotSame_Expected()
    {
        var options1 = new SpannerOptions { ConnectionString = "test" };
        var options2 = options1 with { };

        _ = await Assert.That(options1).IsEqualTo(options2).And.IsNotSameReferenceAs(options2);
    }
}
