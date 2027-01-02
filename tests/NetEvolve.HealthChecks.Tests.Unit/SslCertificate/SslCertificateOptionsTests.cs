namespace NetEvolve.HealthChecks.Tests.Unit.SslCertificate;

using System;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SslCertificate;

[TestGroup(nameof(SslCertificate))]
public sealed class SslCertificateOptionsTests
{
    [Test]
    public async Task Options_Defaults_Expected()
    {
        var options = new SslCertificateOptions();

        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Host).IsNull();
            _ = await Assert.That(options.Port).IsEqualTo(443);
            _ = await Assert.That(options.ExpiryThreshold).IsEqualTo(TimeSpan.FromDays(30));
            _ = await Assert.That(options.Timeout).IsEqualTo(5000);
            _ = await Assert.That(options.CheckCertificateRevocation).IsTrue();
            _ = await Assert.That(options.ChainPolicy).IsNull();
        }
    }
}
