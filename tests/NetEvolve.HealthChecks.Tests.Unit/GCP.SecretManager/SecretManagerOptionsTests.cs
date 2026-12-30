namespace NetEvolve.HealthChecks.Tests.Unit.GCP.SecretManager;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.SecretManager;

[TestGroup($"{nameof(GCP)}.{nameof(SecretManager)}")]
public sealed class SecretManagerOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new SecretManagerOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
