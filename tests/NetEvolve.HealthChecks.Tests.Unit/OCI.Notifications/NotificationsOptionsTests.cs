namespace NetEvolve.HealthChecks.Tests.Unit.OCI.Notifications;

using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Notifications;

[TestGroup($"{nameof(OCI)}.{nameof(Notifications)}")]
public sealed class NotificationsOptionsTests
{
    [Test]
    public async Task Ctor_Default_ExpectedValues()
    {
        // Arrange / Act
        var options = new NotificationsOptions();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(options.Timeout).IsEqualTo(100);
            _ = await Assert.That(options.KeyedService).IsNull();
        }
    }
}
