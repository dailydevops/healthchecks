namespace NetEvolve.HealthChecks.Tests.Unit.Dns;

using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Dns;

[TestGroup(nameof(Dns))]
public sealed class DnsOptionsTests
{
    [Test]
    public async Task Options_Defaults_Expected()
    {
        var options = new DnsOptions();

        using (Assert.Multiple())
        {
            _ = await Assert.That(options.HostName).IsNull();
            _ = await Assert.That(options.ExpectedAddresses).IsEmpty();
            _ = await Assert.That(options.Timeout).IsEqualTo(1000);
        }
    }
}
