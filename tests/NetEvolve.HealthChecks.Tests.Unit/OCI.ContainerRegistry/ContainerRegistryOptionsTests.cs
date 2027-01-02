namespace NetEvolve.HealthChecks.Tests.Unit.OCI.ContainerRegistry;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.ContainerRegistry;

[TestGroup($"{nameof(OCI)}.{nameof(ContainerRegistry)}")]
public sealed class ContainerRegistryOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new ContainerRegistryOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
