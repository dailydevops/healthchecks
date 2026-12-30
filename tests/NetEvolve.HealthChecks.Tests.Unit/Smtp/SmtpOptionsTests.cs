namespace NetEvolve.HealthChecks.Tests.Unit.Smtp;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Smtp;

[TestGroup(nameof(Smtp))]
public sealed class SmtpOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new SmtpOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
        }
    }
}
