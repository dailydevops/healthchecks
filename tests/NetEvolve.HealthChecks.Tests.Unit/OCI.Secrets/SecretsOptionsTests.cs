namespace NetEvolve.HealthChecks.Tests.Unit.OCI.Secrets;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Secrets;

[TestGroup($"{nameof(OCI)}.{nameof(Secrets)}")]
public sealed class SecretsOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new SecretsOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
