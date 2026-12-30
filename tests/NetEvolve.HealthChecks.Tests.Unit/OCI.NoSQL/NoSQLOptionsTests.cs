namespace NetEvolve.HealthChecks.Tests.Unit.OCI.NoSQL;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.NoSQL;

[TestGroup($"{nameof(OCI)}.{nameof(NoSQL)}")]
public sealed class NoSQLOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new NoSQLOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
