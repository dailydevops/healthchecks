namespace NetEvolve.HealthChecks.Tests.Unit.OCI.Functions;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Functions;

[TestGroup($"{nameof(OCI)}.{nameof(Functions)}")]
public sealed class FunctionsOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new FunctionsOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
