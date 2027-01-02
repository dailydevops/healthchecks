namespace NetEvolve.HealthChecks.Tests.Unit.GCP.ArtifactRegistry;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.ArtifactRegistry;

[TestGroup($"{nameof(GCP)}.{nameof(ArtifactRegistry)}")]
public sealed class ArtifactRegistryOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new ArtifactRegistryOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
