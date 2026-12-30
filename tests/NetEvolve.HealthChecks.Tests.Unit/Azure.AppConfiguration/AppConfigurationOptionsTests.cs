namespace NetEvolve.HealthChecks.Tests.Unit.Azure.AppConfiguration;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.AppConfiguration;

[TestGroup($"{nameof(Azure)}.{nameof(AppConfiguration)}")]
public sealed class AppConfigurationOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new AppConfigurationOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
