namespace NetEvolve.HealthChecks.Tests.Unit.OCI.ObjectStorage;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.ObjectStorage;

[TestGroup($"{nameof(OCI)}.{nameof(ObjectStorage)}")]
public sealed class ObjectStorageOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new ObjectStorageOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
