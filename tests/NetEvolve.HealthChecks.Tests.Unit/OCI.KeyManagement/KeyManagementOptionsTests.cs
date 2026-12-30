namespace NetEvolve.HealthChecks.Tests.Unit.OCI.KeyManagement;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.KeyManagement;

[TestGroup($"{nameof(OCI)}.{nameof(KeyManagement)}")]
public sealed class KeyManagementOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new KeyManagementOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
