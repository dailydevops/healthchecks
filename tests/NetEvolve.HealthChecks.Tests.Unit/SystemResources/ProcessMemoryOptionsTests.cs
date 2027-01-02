namespace NetEvolve.HealthChecks.Tests.Unit.SystemResources;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SystemResources;

[TestGroup(nameof(SystemResources))]
public sealed class ProcessMemoryOptionsTests
{
    [Test]
    public async Task Options_Defaults_Expected()
    {
        var options = new ProcessMemoryOptions();

        using (Assert.Multiple())
        {
            _ = await Assert.That(options.DegradedAboveMegabytes).IsEqualTo(0);
            _ = await Assert.That(options.UnhealthyAboveMegabytes).IsEqualTo(0);
            _ = await Assert.That(options.Timeout).IsEqualTo(1000);
        }
    }
}
