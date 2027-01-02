namespace NetEvolve.HealthChecks.Tests.Unit.SystemResources;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SystemResources;

[TestGroup(nameof(SystemResources))]
public sealed class DiskSpaceOptionsTests
{
    [Test]
    public async Task Options_Defaults_Expected()
    {
        var options = new DiskSpaceOptions();

        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Path).IsNull();
            _ = await Assert.That(options.DegradedBelowMegabytes).IsEqualTo(0);
            _ = await Assert.That(options.UnhealthyBelowMegabytes).IsEqualTo(0);
            _ = await Assert.That(options.Timeout).IsEqualTo(1000);
        }
    }
}
