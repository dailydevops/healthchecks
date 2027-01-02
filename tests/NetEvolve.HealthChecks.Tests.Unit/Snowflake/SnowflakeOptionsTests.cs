namespace NetEvolve.HealthChecks.Tests.Unit.Snowflake;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Snowflake;

[TestGroup(nameof(Snowflake))]
public sealed class SnowflakeOptionsTests
{
    [Test]
    public async Task Options_NotSame_Expected()
    {
        var options1 = new SnowflakeOptions { ConnectionString = "test" };
        var options2 = options1 with { };

        _ = await Assert.That(options1).IsEqualTo(options2).And.IsNotSameReferenceAs(options2);
    }
}
