namespace NetEvolve.HealthChecks.Tests.Unit.Sftp;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Sftp;

[TestGroup(nameof(Sftp))]
public sealed class SftpOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new SftpOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
        }
    }
}
