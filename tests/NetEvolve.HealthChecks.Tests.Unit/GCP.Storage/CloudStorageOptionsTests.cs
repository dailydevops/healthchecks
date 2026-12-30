namespace NetEvolve.HealthChecks.Tests.Unit.GCP.Storage;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.GCP.Storage;

[TestGroup($"{nameof(GCP)}.{nameof(Storage)}")]
public sealed class CloudStorageOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new CloudStorageOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
