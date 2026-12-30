namespace NetEvolve.HealthChecks.Tests.Unit.Weaviate;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Weaviate;

[TestGroup(nameof(Weaviate))]
public sealed class WeaviateOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new WeaviateOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
