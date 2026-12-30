namespace NetEvolve.HealthChecks.Tests.Unit.OCI.Queue;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Queue;

[TestGroup($"{nameof(OCI)}.{nameof(Queue)}")]
public sealed class QueueOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new QueueOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
