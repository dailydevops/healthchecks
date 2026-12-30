namespace NetEvolve.HealthChecks.Tests.Unit.OCI.Streaming;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Streaming;

[TestGroup($"{nameof(OCI)}.{nameof(Streaming)}")]
public sealed class StreamingOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new StreamingOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
